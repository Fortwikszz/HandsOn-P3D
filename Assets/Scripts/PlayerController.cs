using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerController : MonoBehaviour
{
    // Rigidbody of the player.
    private Rigidbody rb;

    // Variable to keep track of collected PickUp objects.
    private int count;

    // Movement along X and Y axes.
    private float movementX;
    private float movementY;

    // Speed at which the player moves.
    public float speed = 10f;

    // UI text component to display count of PickUp objects collected.
    public TextMeshProUGUI countText;

    // UI object to display winning or losing text.
    public GameObject winTextObject;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        count = 0;
        SetCountText();

        if (winTextObject != null)
        {
            winTextObject.SetActive(false);
        }
    }

    void OnMove(InputValue movementValue)
    {
        Vector2 movementVector = movementValue.Get<Vector2>();
        movementX = movementVector.x;
        movementY = movementVector.y;
    }

    void SetCountText()
    {
        if (countText != null)
        {
            countText.text = "Count: " + count.ToString();
        }

        if (count >= 12)
        {
            if (winTextObject != null)
            {
                winTextObject.SetActive(true);
                TextMeshProUGUI winTmp = winTextObject.GetComponent<TextMeshProUGUI>();
                if (winTmp != null)
                {
                    winTmp.text = "You Win!";
                }
            }

            GameObject enemy = GameObject.FindGameObjectWithTag("Enemy");
            if (enemy != null)
            {
                Destroy(enemy);
            }
        }
    }

    void FixedUpdate()
    {
        Vector3 movement = new Vector3(movementX, 0.0f, movementY);
        rb.AddForce(movement * speed);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("PickUp"))
        {
            other.gameObject.SetActive(false);
            count = count + 1;
            SetCountText();
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Enemy"))
        {
            Destroy(gameObject);

            if (winTextObject != null)
            {
                winTextObject.SetActive(true);
                TextMeshProUGUI loseTmp = winTextObject.GetComponent<TextMeshProUGUI>();
                if (loseTmp != null)
                {
                    loseTmp.text = "You Lose!";
                }
            }
        }
    }
}
