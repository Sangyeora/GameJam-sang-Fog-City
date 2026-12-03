using UnityEngine;

namespace FogCity
{
    public sealed class FogCityTuning : ScriptableObject
    {
        [Header("帕特里克")]
        [Range(1f, 10f), InspectorName("移动速度"), Tooltip("每秒移动多少 Unity 单位。")]
        public float walkSpeed = 4.7f;

        [Range(.2f, 2f), InspectorName("跳跃高度"), Tooltip("平地起跳的目标高度。")]
        public float jumpHeight = .8533333f;

        [Range(10f, 40f), InspectorName("重力")]
        public float gravity = 24f;

        [Range(90f, 1440f), InspectorName("转身速度"), Tooltip("每秒最多能转多少度。")]
        public float turnSpeed = 680f;

        [Range(2f, 28f), InspectorName("眼睛跟随速度")]
        public float gazeResponse = 13f;

        [Header("第三人称镜头")]
        [Range(25f, 75f), InspectorName("俯视角"), Tooltip("角度越大，越接近正上方。")]
        public float cameraPitch = 46.1017f;

        [Range(6f, 32f), InspectorName("镜头距离")]
        public float cameraDistance = 14.71054f;

        [Range(24f, 60f), InspectorName("镜头视野")]
        public float cameraFov = 31f;

        [Range(2f, 18f), InspectorName("镜头跟随速度")]
        public float cameraResponse = 9f;

        [Header("探索")]
        [Range(.5f, 6f), InspectorName("内置互动距离"), Tooltip("应用于内置路牌和苔痕。场景中自建的互动点有自己的距离。")]
        public float interactionDistance = 2.6f;

        [Range(3f, 60f), InspectorName("自动存档间隔（秒）")]
        public float autoSaveSeconds = 8f;

        [Header("雾")]
        [InspectorName("启用雾气")]
        public bool fogEnabled = true;

        [InspectorName("雾色")]
        public Color fogColor = new(.41f, .48f, .60f);

        [Range(1f, 70f), InspectorName("雾开始距离")]
        public float fogStart = 12.5f;

        [Range(2f, 150f), InspectorName("最浓雾距离"), Tooltip("会自动保持在雾开始距离之外。")]
        public float fogEnd = 44f;
    }
}
