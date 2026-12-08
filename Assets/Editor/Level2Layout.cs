using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Ponyo/Level 2 Layout")]
public sealed class Level2Layout : ScriptableObject
{
    public enum Group { Gameplay, Decor_Proche, Decor_Intermediaire, Decor_Lointain, Hazards, Platforms, Checkpoints, EndTrigger }

    [Serializable]
    public sealed class Element
    {
        public string name;
        public Group group;
        public GameObject prefab;
        public Vector3 position;
        public Vector3 rotation;
        public Vector3 scale = Vector3.one;
    }

    [Serializable]
    public sealed class Section
    {
        public string name;
        [Min(0.01f)] public float length;
        public bool build;
        public List<Element> elements = new();
    }

    [Min(0.01f)] public float playerSpeed = 3.2f;
    [Min(0.01f)] public float runSpeedMultiplier = 1.15f;
    [Min(0.01f)] public float duration = 105f;
    [Min(0.01f)] public float cameraZoom = 1.2f;
    public float coastalElevationOffset = -0.348f;
    public List<Section> sections = new();
    public Material skybox;
    public Vector3 playerSpawn = new(0.65f, 0.12f, 0f);

    [Header("Level 2 - water introduction")]
    public Level2IntroSettings intro = new();

    [Header("Display 2 - flat camera")]
    public bool flatCameraEnabled;
    public Vector3 flatCameraPosition = new(8f, 4f, -40f);
    public Vector3 flatCameraRotation;
    [Min(0.1f)] public float flatCameraSize = 4.5f;
    public Vector2 flatCameraFollowOffset = new(4.35f, 3.44f);

    [Header("Display 3 - strict 2D side view")]
    public bool sideCameraEnabled = true;
    public Vector3 sideCameraPosition = new(7f, 3.8f, -40f);
    [Min(.1f)] public float sideCameraSize = 5.117222f;
    public Vector2 sideCameraFollowOffset = new(3.35f, 3.24f);
    [Range(.02f,.2f)] public float sideCameraWaterBand = .08f;

    public float TotalDistance => playerSpeed * duration;
    public float RunSpeed => playerSpeed * runSpeedMultiplier;
}
