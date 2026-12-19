"""Create a Windows UnityFS bundle of binary TextAssets without Unity Editor."""
from pathlib import Path
from struct import pack
import hashlib
import sys

out = Path(__file__).resolve().parents[1] / "bin"
sys.path.insert(0, str(out.parents[1] / ".deps" / "pytools"))
import UnityPy
from UnityPy.helpers import Tpk, TypeTreeHelper
from UnityPy.helpers.UnityVersion import UnityVersion
from UnityPy.streams import EndianBinaryWriter

version = "6000.0.85f2"
names = ["Ammo556Model", "Ammo9mmModel", "Ironwatch", "Pistol9mmModel", "Nightguard", "NightguardPouch"]
names += ["NightguardHelmet", "NightguardChest", "NightguardLegs"]
meshes = [(out/"mesh"/(name+".bytes")).read_bytes() for name in names]
def align(buf, n=4):
    return buf + bytes(-len(buf) % n)

def string(blob):
    return align(pack("<I", len(blob)) + blob)

def pointer(index):
    return {"m_FileID": 0, "m_PathID": index}

def info(index):
    return {"preloadIndex": max(0,index-2), "preloadSize": int(index!=0), "asset": pointer(index)}

# Unity 6000.0.85f2 built-in type fingerprints. All payloads come from Art/.
types = [(142, "97da5f4688e45a57c8b42d4f42497297"), (49, "486ba4e15dbd6aea8ac1a064305889c8")]
meta = version.encode()+b"\0"+pack("<i?i", 19, True, len(types))
for cid, fingerprint in types:
    tree = Tpk.get_typetree_node(cid, UnityVersion.from_str(version))
    for node in tree.traverse():
        node.m_RefTypeHash = 0
        node.m_TypeFlags = int(node.m_Type == "Array")
    writer = EndianBinaryWriter(endian="<")
    tree.dump_blob(writer, 22)
    meta += pack("<i?h", cid, False, -1)+bytes.fromhex(fingerprint)+writer.bytes+bytes(4)

directory = dict(m_Name="allthegunz", m_AssetBundleName="allthegunz", m_Dependencies=[],
    m_PreloadTable=[pointer(i) for i in range(2, 2+len(names))], m_MainAsset=info(0), m_RuntimeCompatibility=1,
    m_Container=[("assets/allthegunz/"+n.lower()+".bytes",info(i)) for i,n in enumerate(names,2)],
    m_IsStreamedSceneAssetBundle=False, m_ExplicitDataLayout=1, m_PathFlags=0, m_SceneHashes=[])
writer = EndianBinaryWriter(endian="<")
TypeTreeHelper.write_typetree(directory,Tpk.get_typetree_node(142,UnityVersion.from_str(version)),writer)
objects = [writer.bytes]+[string(n.encode())+string(blob) for n,blob in zip(names,meshes)]
meta += pack("<i",len(objects))
data = b""
for i,blob in enumerate(objects,1):
    meta = align(meta)+pack("<qqIi",i,len(data),len(blob),int(i!=1))
    data = align(data+blob,8)
meta += bytes(13)  # no scripts, external files, referenced types or user information
offset = 48+len(align(meta,16))
serialized = pack(">5IIQQQ",0,0,22,0,0,len(meta),offset+len(data),offset,0)+align(meta,16)+data
cab = b"CAB-"+hashlib.md5(serialized).hexdigest().encode()+b"\0"
size = len(serialized)
blocks = bytes(16)+pack(">IIIHIQQI",1,size,size,0,1,0,size,4)+cab
prefix = b"UnityFS\0"+pack(">I",8)+b"5.x.x\0"+version.encode()+b"\0"
total = len(align(prefix+bytes(20),16))+len(align(blocks,16))+size
bundle = align(prefix+pack(">QIII",total,len(blocks),len(blocks),0x240),16)+align(blocks,16)+serialized

# Reopen the finished container, follow its object pointers and compare every byte.
env = UnityPy.load(bundle)
assert len(env.container)==len(names)
for name,original in zip(names,meshes):
    asset = env.container["assets/allthegunz/"+name.lower()+".bytes"].read()
    assert asset.m_Name==name and asset.m_Script.encode("utf8","surrogateescape")==original
    print("Verified",name,len(original),"bytes")
(out/"allthegunz").write_bytes(bundle)
print("UnityFS",len(bundle),"bytes")
