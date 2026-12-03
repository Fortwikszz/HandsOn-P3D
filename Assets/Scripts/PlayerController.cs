using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerController : MonoBehaviour
{
    // Rigidbody of the player.
    private Rigidbody rb;
    private SphereCollider sphereCollider;
    private JellyBounce jellyBounce;

    // Variable to keep track of collected PickUp objects.
    private int count;

    // Movement along X and Y axes.
    private float movementX;
    private float movementY;

    // Jump timing helpers for responsive jumping even while bouncing.
    private float lastGroundedTime = -10f;
    private float lastJumpPressedTime = -10f;

    [Header("Movement & Jumping")]
    public float speed = 10f;
    public float jumpForce = 7.5f;
    public float coyoteTime = 0.14f;
    public float jumpBufferTime = 0.14f;
    public float groundCheckMargin = 0.18f;

    [Header("UI References")]
    public TextMeshProUGUI countText;
    public GameObject winTextObject;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        sphereCollider = GetComponent<SphereCollider>();
        jellyBounce = GetComponent<JellyBounce>();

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

    void OnJump(InputValue value)
    {
        if (value.isPressed)
        {
            lastJumpPressedTime = Time.time;
        }
    }

    private bool CheckGrounded()
    {
        float radius = sphereCollider != null ? sphereCollider.radius * transform.lossyScale.y : 0.5f;
        return Physics.Raycast(
            transform.position,
            Vector3.down,
            radius + groundCheckMargin,
            ~0,
            QueryTriggerInteraction.Ignore
        );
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
        if (CheckGrounded())
        {
            lastGroundedTime = Time.time;
        }

        Vector3 movement = new Vector3(movementX, 0.0f, movementY);
        rb.AddForce(movement * speed);

        bool canJump = (Time.time - lastGroundedTime) <= coyoteTime;
        bool hasBufferedJump = (Time.time - lastJumpPressedTime) <= jumpBufferTime;

        if (canJump && hasBufferedJump)
        {
            Vector3 vel = rb.linearVelocity;
            if (vel.y < 0f)
            {
                vel.y = 0f;
                rb.linearVelocity = vel;
            }

            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

            if (jellyBounce != null)
            {
                jellyBounce.ApplyImpulseDeformation(Vector3.up, jellyBounce.jumpStretch);
            }

            lastGroundedTime = -10f;
            lastJumpPressedTime = -10f;
        }
    }

    void OnCollisionStay(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                lastGroundedTime = Time.time;
                break;
            }
        }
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
