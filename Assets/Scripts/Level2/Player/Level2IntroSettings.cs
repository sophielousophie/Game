using System;
using UnityEngine;

[Serializable]
public sealed class Level2IntroSettings
{
    public bool playOnStart = true;
    [Min(.01f)] public float underwaterDuration = .3f;
    [Min(.01f)] public float jumpDuration = .8f;
    [Min(0f)] public float landingDuration = .2f;
    [Min(.01f)] public float runBlendDuration = .2f;
    [Min(0f)] public float jumpHeight = 2.2f;
    [Tooltip("Positions in coastal coordinates, before the layout elevation offset. Player centre, except WaterSurfacePoint.")]
    public Vector3 waterSpawnPosition = new(3.65f, -.15f, 0f);
    public Vector3 waterSurfacePosition = new(3.65f, .67f, 0f);
    public Vector3 landingPosition = new(6.6f, 1.735f, 0f);
}
