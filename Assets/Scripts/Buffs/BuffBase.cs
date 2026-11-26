using UnityEngine;
using TMPro;

public abstract class BuffBase : MonoBehaviour
{
    [Header("Movement & Crate HP")]
    public float fallSpeed = 2.0f;
    public float lifetime = 20f;
    public float despawnZ = -7.5f;
    public float crateHealth = 20f;

    [Header("Magnet")]
    public float magnetSpeed = 12f;

    public bool IsCollected { get; private set; }

    private bool _magnetized;
    private Transform _player;
    private float _bobOffset;
    private float _currentHP;
    private TextMeshPro _label;
    private string _baseLabelText;
    private Transform _visualModel;

    protected virtual void Start()
    {
        _player = GameObject.FindGameObjectWithTag("Player")?.transform;
        _bobOffset = Random.Range(0f, Mathf.PI * 2f);
        _currentHP = crateHealth;
        if (transform.childCount > 0)
        {
            var first = transform.GetChild(0);
            if (first.GetComponent<TextMeshPro>() == null)
                _visualModel = first;
        }
        _label = GetComponentInChildren<TextMeshPro>();
        if (_label != null)
        {
            _baseLabelText = _label.text;
            RefreshLabel();
        }
        Destroy(gameObject, lifetime);
    }

    protected virtual void Update()
    {
        if (IsCollected) return;

        if (_visualModel != null)
            _visualModel.Rotate(0f, 65f * Time.deltaTime, 0f, Space.Self);

        if (_magnetized && _player != null)
        {
            Vector3 target = _player.position + Vector3.up * 0.5f;
            transform.position = Vector3.MoveTowards(transform.position, target, magnetSpeed * Time.deltaTime);
        }
        else
        {
            transform.Translate(Vector3.back * fallSpeed * Time.deltaTime, Space.World);
            float y = 0.25f + Mathf.Sin(Time.time * 3.5f + _bobOffset) * 0.12f;
            transform.position = new Vector3(transform.position.x, y, transform.position.z);
        }

        if (transform.position.z < despawnZ)
            Destroy(gameObject);
    }

    public void Magnetize() => _magnetized = true;

    public void TakeDamage(float damage)
    {
        if (IsCollected) return;
        _currentHP -= damage;
        AudioManager.Instance?.PlayHit();
        DamagePopup.Create(transform.position, Mathf.Max(1, Mathf.RoundToInt(damage)));
        RefreshLabel();

        if (_currentHP <= 0f)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                Collect(player);
        }
    }

    private void RefreshLabel()
    {
        if (_label == null) return;
        _label.text = $"{_baseLabelText}\n[{Mathf.CeilToInt(Mathf.Max(0f, _currentHP))}]";
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsCollected && other.CompareTag("Player"))
        {
            Collect(other.gameObject);
        }
    }

    private void Collect(GameObject player)
    {
        if (IsCollected) return;
        IsCollected = true;
        AudioManager.Instance?.PlayBuffPickup();
        HitEffect.Spawn(transform.position + Vector3.up * 0.5f, new Color(0.2f, 1f, 0.5f), 0.35f, 1.4f, 0.22f);
        Apply(player);
        Destroy(gameObject);
    }

    protected abstract void Apply(GameObject player);
}
