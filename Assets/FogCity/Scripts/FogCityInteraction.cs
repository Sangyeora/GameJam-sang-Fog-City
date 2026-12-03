using UnityEngine;

namespace FogCity
{
    [AddComponentMenu("Fog City/Interaction")]
    [DisallowMultipleComponent]
    public sealed class FogCityInteraction : MonoBehaviour
    {
        [SerializeField, InspectorName("地点名称"), Tooltip("玩家靠近后显示的地点名称。")]
        private string place = "街边留言";

        [SerializeField, InspectorName("互动提示"), Tooltip("玩家走近时，E 键旁显示的提示。")]
        private string prompt = "查看留言";

        [SerializeField, InspectorName("对白"), TextArea(2, 5), Tooltip("玩家按 E 后打开的文字。")]
        private string message = "今天的雾淡了些。过桥时记得听钟声。";

        [SerializeField, InspectorName("互动距离"), Range(.5f, 6f), Tooltip("从物体位置算起的水平距离。")]
        private float radius = 2.6f;

        private CityPoint cachedPoint;

        internal float Radius => Mathf.Clamp(radius, .5f, 6f);

        internal CityPoint CreatePoint()
        {
            string displayName = string.IsNullOrWhiteSpace(place) ? gameObject.name : place;
            Vector3 position = transform.position;
            if (cachedPoint == null || cachedPoint.Position != position ||
                cachedPoint.Place != displayName || cachedPoint.Prompt != prompt || cachedPoint.Message != message)
                cachedPoint = new CityPoint(null, displayName, position, prompt, message);
            return cachedPoint;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(.92f, .66f, .27f);
            Vector3 center = transform.position;
            Gizmos.DrawWireSphere(center, .15f);
            Vector3 previous = center + Vector3.right * Radius;
            const int segments = 32;
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * (2f * Mathf.PI / segments);
                Vector3 next = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Radius;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
        }
    }
}
