using System.Collections.Generic;
using UnityEngine;

namespace AllTheGunz
{
    // Only live equipped mounts affect clearance. This also works for remote
    // players, without consulting the local inventory or patching equip logic.
    public sealed class NightguardFit : MonoBehaviour
    {
        [SerializeField] internal bool Chest;
        private static readonly List<NightguardFit> Active = new List<NightguardFit>();
        private Player owner;

        private void OnEnable()
        {
            owner = GetComponentInParent<Player>();
            if (owner) Active.Add(this);
        }

        private void OnDisable() { Active.Remove(this); }

        internal static bool Worn(Player player, bool chest)
        {
            foreach (var fit in Active)
                if (fit.owner == player && fit.Chest == chest) return true;
            return false;
        }
    }
}
