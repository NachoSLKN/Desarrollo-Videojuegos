using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    public float secondsPerDay = 60f;

    void Update()
    {
        if (secondsPerDay <= 0f) return;

        float speed = 360f / secondsPerDay;
        transform.Rotate(Vector3.right, speed * Time.deltaTime, Space.Self);
    }
}