using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The swinging parts of a low-poly person: legs on hip pivots and the arms, found under the torso by name.
    /// Walkers and Actors swing them with their step.
    /// </summary>
    public struct Limbs
    {
        Transform hipL, hipR, armL, armR;
        Quaternion hipLRest, hipRRest, armLRest, armRRest;

        public static Limbs Find(Transform torso)
        {
            var l = new Limbs();
            if (!torso) return l;
            l.hipL = torso.Find("HipL");
            l.hipR = torso.Find("HipR");
            l.armL = torso.Find("ArmL");
            l.armR = torso.Find("ArmR");
            if (l.hipL) l.hipLRest = l.hipL.localRotation;
            if (l.hipR) l.hipRRest = l.hipR.localRotation;
            if (l.armL) l.armLRest = l.armL.localRotation;
            if (l.armR) l.armRRest = l.armR.localRotation;
            return l;
        }

        /// <summary>Legs swing by angle degrees (opposite each other), arms against the legs at 60%.</summary>
        public void Swing(float angle)
        {
            if (hipL) hipL.localRotation = hipLRest * Quaternion.Euler(angle, 0f, 0f);
            if (hipR) hipR.localRotation = hipRRest * Quaternion.Euler(-angle, 0f, 0f);
            if (armL) armL.localRotation = armLRest * Quaternion.Euler(-angle * 0.6f, 0f, 0f);
            if (armR) armR.localRotation = armRRest * Quaternion.Euler(angle * 0.6f, 0f, 0f);
        }
    }
}
