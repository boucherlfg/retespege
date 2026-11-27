using UnityEngine;

namespace Frigga.Examples
{
    /// <summary>
    /// A simple 2D player movement script.
    /// Not mean for production scenarios.
    /// </summary>
    public class FriggaPlayerMovement2D : MonoBehaviour
    {
        public float MoveSpeed = 5f;
        
        private Vector2 _movement;
        private Rigidbody2D _rigidbody;
        private SpriteRenderer _spriteRenderer;

        public void Start()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _rigidbody = GetComponent<Rigidbody2D>();
        }

        public void Update()
        {
            _movement.x = InputHelper.GetHorizontalAxis();
            _movement.y = InputHelper.GetVerticalAxis();
            
            // Flip sprite if needed
            var flipSprite = _spriteRenderer.flipX ? _movement.x > 0.01f : _movement.x < -0.01f;
            if (flipSprite)
            {
                _spriteRenderer.flipX = !_spriteRenderer.flipX;
            }
        }

        public void FixedUpdate()
        {
            _rigidbody.MovePosition(_rigidbody.position + _movement.normalized * MoveSpeed * Time.fixedDeltaTime);
        }
    }
}