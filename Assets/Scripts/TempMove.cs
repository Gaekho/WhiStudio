using UnityEngine;
using System;
using Unity.VisualScripting;
using UnityEngine.InputSystem;

public class TempMove : MonoBehaviour
{
    [SerializeField] private float speed = 1f;

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.wKey.isPressed)
        {
            MoveShip();
        }
    }

    void MoveShip()
    {
        float x = gameObject.transform.position.x;
        float y = gameObject.transform.position.y;
        float z = gameObject.transform.position.z;
        x += speed;
        gameObject.transform.position = new(x, y, z);
    }
}
