using UnityEngine;

public class MakeCameraFollow : MonoBehaviour
{
    public static int ActiveCount { get; private set; }

    public float speed = 10;
    private Camera _camera;

    private void OnEnable() => ActiveCount++;
    private void OnDisable() => ActiveCount--;

    void Start()
    {
        _camera = Camera.main;

        SetCameraPosition(transform.position);
    }

    void Update()
    {
        SetCameraPosition(Vector2.Lerp(_camera.transform.position, transform.position, speed * Time.deltaTime));
    }

    private void SetCameraPosition(Vector2 newPosition)
    {
        _camera = Camera.main;
        var position = _camera.transform.position;
        var z = position.z;
        position = newPosition;
        position.z = z;
        _camera.transform.position = position;
    }
}
