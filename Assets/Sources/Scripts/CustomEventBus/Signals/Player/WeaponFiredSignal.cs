using UnityEngine;

public class WeaponFiredSignal
{
    public readonly Vector3 Origin;
    public readonly Vector3 TargetPoint;

    public WeaponFiredSignal(Vector3 origin, Vector3 targetPoint)
    {
        Origin = origin;
        TargetPoint = targetPoint;
    }
}