using UnityEngine;

public class CameraController : MonoBehaviour
{
    // The player the camera should follow
    public Transform player;

    public float xSpeed = 5f;
    public float ySpeed = 5f;
    
    // Update is called once per frame
    void Update()
    {
        // If no player, don't destroy the program
        if (!player) return;

        Vector3 targetPos = new Vector3(player.position.x, player.position.y, transform.position.z);
        // Smoothly interpolate the camera’s X and Y
        float newX = Mathf.Lerp(transform.position.x, targetPos.x, Time.deltaTime * xSpeed);
        float newY = Mathf.Lerp(transform.position.y, targetPos.y, Time.deltaTime * ySpeed);
        transform.position = new Vector3(newX, newY, transform.position.z);
    }
}