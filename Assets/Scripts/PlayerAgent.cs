using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine.InputSystem;
using System.Collections;
using System.Threading;


public class PlayerAgent : Agent
{
    [SerializeField] private Transform _enemy;
    [SerializeField] private Renderer _groundRenderer;
    [SerializeField] private float _moveSpeed = 1.5f;
    [SerializeField] private float _rotationSpeed = 180f;

    private Renderer _renderer;

    [HideInInspector] public int CurrentEpisode = 0;
    [HideInInspector] public float CumulativeReward = 0f;

    private Color _defaultGroundColor;
    private Coroutine _flashGroundCoroutine;

    [Header("Bullet Variables")]
    public float bulletSpeed;
    public float shootCooldown;

    [Header("Initial Setup")]
    public Transform bulletSpawnTransform;
    public GameObject bulletPrefab;

    [SerializeField] private Transform _worldObjectHolder;
    private float _lastTimeShoot;
    public override void Initialize()
    {
        Debug.Log("Initialize()");

        _renderer = GetComponent<Renderer>();
        CurrentEpisode = 0;
        CumulativeReward = 0f;

        if(_groundRenderer != null)
        {
            _defaultGroundColor = _groundRenderer.material.color;
        }

        _worldObjectHolder = transform.parent.Find("WorldObjectHolder").transform;
    }

    public override void OnEpisodeBegin()
    {
        Debug.Log("OnEpisodeBegin()");

        // Faz piscar o chão com cor dependendo se a reward foi positiva ou não
        if(_groundRenderer != null && CumulativeReward != 0f)
        {
            Color flashColor = (CumulativeReward > 0f) ? Color.green : Color.red;

            if(_flashGroundCoroutine != null)
            {
                StopCoroutine(_flashGroundCoroutine);
            }

            _flashGroundCoroutine = StartCoroutine(FlashGround(flashColor, 3.0f));
        }

        // Limpa balas do episódio anterior
        foreach (Transform child in _worldObjectHolder)
        {
            if(child.CompareTag("Bullet"))
            {
                Destroy(child.gameObject);
            }
        }

        // Incrementa contagem de episódio
        CurrentEpisode++;

        // Reinicia a recompensa acumulada do episódio
        CumulativeReward = 0f;

        // Reinicia a cor do jogador
        _renderer.material.color = new Color32(0, 171, 255, 255);

        // Reinicia o tempo desde o último tiro
        _lastTimeShoot = 0f;

        SpawnObjects();
    }

    private IEnumerator FlashGround(Color targetColor, float duration)
    {
        float elapsedTime = 0f;

        _groundRenderer.material.color = targetColor;

        while(elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            _groundRenderer.material.color = Color.Lerp(targetColor, _defaultGroundColor, elapsedTime / duration);
            yield return null;
        }
    }

    private void SpawnObjects()
    {
        transform.localRotation = Quaternion.identity;
        transform.localPosition = new Vector3(0f, 0.3f, 0f);

        // Randomize the direction on the Y-axis
        float randomAngle = Random.Range(0f, 360f);
        Vector3 randomDirection = Quaternion.Euler(0f, randomAngle, 0f) * Vector3.forward;

        // Randomize distance
        float randomDistance = Random.Range(1f, 2.5f);
        
        // Calculate enemy position
        Vector3 enemyPosition = transform.localPosition + randomDirection * randomDistance;

        // Apply enemy position
        _enemy.localPosition = new Vector3(enemyPosition.x, 0.3f, enemyPosition.z);
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        // The Player's position
        float playerPosX_normalized = transform.localPosition.x / 5f;
        float playerPosZ_normalized = transform.localPosition.z / 5f;

        // The Player's direction (on the Y axis)
        float playerRotation_normalized = (transform.localRotation.eulerAngles.y / 360f) * 2f - 1f;

        sensor.AddObservation(playerPosX_normalized);
        sensor.AddObservation(playerPosZ_normalized);
        sensor.AddObservation(playerRotation_normalized);
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var discreteActionsOut = actionsOut.DiscreteActions;

        discreteActionsOut[0] = 0;
        discreteActionsOut[1] = 0;

        if (Keyboard.current.upArrowKey.isPressed)
        {
            discreteActionsOut[0] = 1;
        } 
        else if (Keyboard.current.leftArrowKey.isPressed)
        {
            discreteActionsOut[0] = 2;
        }
        else if (Keyboard.current.rightArrowKey.isPressed)
        {
            discreteActionsOut[0] = 3;
        } 


        if (Keyboard.current.spaceKey.isPressed)
        {
            discreteActionsOut[1] = 1;
        }
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        MoveAgent(actions.DiscreteActions);

        AddReward(-2f / MaxStep);

        CumulativeReward = GetCumulativeReward();
    }

    public void MoveAgent(ActionSegment<int> act)
    {
        switch(act[0])
        {
            case 1:  // Move forward
                transform.position += transform.forward * +_moveSpeed * Time.deltaTime;
                break;
            case 2:  // Rotate left
                transform.Rotate(0f, -_rotationSpeed * Time.deltaTime, 0f);
                break;
            case 3:  // Rotate right
                transform.Rotate(0f, _rotationSpeed * Time.deltaTime, 0f);
                break;
        }

        switch(act[1])
        {
            case 1:  // Shoot bullet
                if (Time.time - _lastTimeShoot < shootCooldown) break;
                GameObject bullet = Instantiate(bulletPrefab, bulletSpawnTransform.position, bulletSpawnTransform.rotation, _worldObjectHolder);
                bullet.GetComponent<Rigidbody>().AddForce(bullet.transform.forward * bulletSpeed, ForceMode.Impulse);
                bullet.GetComponent<Bullet>().owner = this;
                _lastTimeShoot = Time.time;
                break;
        }
    }

    public void OnBulletHitEnemy()
    {
        Debug.Log("ACERTOU o inimigo!");
        AddReward(+1.0f);  // Grande recompensa por matar o inimigo
        CumulativeReward = GetCumulativeReward();

        EndEpisode();
    }

    public void OnBulletHitWall()
    {   
        // Penalidade por errar o tiro
        AddReward(-0.05f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if(other.gameObject.CompareTag("Enemy"))
        {
            KilledByEnemy();
        }
    }

    private void KilledByEnemy()
    {
        AddReward(-1.0f);  // Grande penalidade por tocar no inimigo
        CumulativeReward = GetCumulativeReward();

        EndEpisode();
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Penalidade por tocar na parede
        if (collision.gameObject.CompareTag("Wall"))
        {
            AddReward(-0.5f);

            // Muda cor do jogador para dor
            if(_renderer != null)
            {
                _renderer.material.color = Color.yellow;
            }
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        // Penalidade se continuar tocando na parede
        if(collision.gameObject.CompareTag("Wall"))
        {
            AddReward(-0.01f * Time.fixedDeltaTime);
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        // Penalidade ao finalmente parar de tocar a parede
        if (collision.gameObject.CompareTag("Wall"))
        {
            AddReward(-0.5f);

            // Volta a cor do jogador ao normal
            if (_renderer != null)
            {
                _renderer.material.color = new Color32(0, 171, 255, 255);
            }
        }
    }
}
