using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public GameObject player;
    public GameObject AIEnemy;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player");
        AIEnemy = GameObject.FindGameObjectWithTag("Enemy");
    }

    void Update()
    {
        transform.position = new Vector3(player.transform.position.x,
            transform.position.y,
            player.transform.position.z - 17);
    }
}

