using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Policies;
using UnityEngine.InputSystem;

public enum Team
{
    Blue = 0,
    Red = 1
}


public class PlayerAgent : Agent
{
    [SerializeField] protected float _moveSpeed = 1.5f;
    [SerializeField] protected float _rotationSpeed = 180f;

    private Renderer _renderer;

    [Header("Bullet Variables")]
    public float bulletSpeed;
    public float shootCooldown;

    [Header("Initial Setup")]
    public Transform bulletSpawnTransform;
    public GameObject bulletPrefab;

    [SerializeField] protected Transform _worldObjectHolder;
    [SerializeField] protected EnvController _envController;
    protected float _lastTimeShoot;

    [HideInInspector] 
    public Team team;

    BehaviorParameters _behaviorParameters;

    public override void Initialize()
    {
        //Debug.Log("Initialize()");

        _renderer = GetComponent<Renderer>();

        _worldObjectHolder = transform.parent.Find("WorldObjectHolder").transform;
        _behaviorParameters = GetComponent<BehaviorParameters>();
        _envController = GetComponentInParent<EnvController>();
        team = _behaviorParameters.TeamId == (int)Team.Blue ? Team.Blue : Team.Red;
    }

    public override void OnEpisodeBegin()
    {
        //Debug.Log("OnEpisodeBegin()");

        // Reinicia a cor do jogador
        _renderer.material.color = team == Team.Blue ? new Color32(0, 171, 255, 255) : Color.red;

        // Reinicia o tempo desde o último tiro
        _lastTimeShoot = 0f;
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

        AddReward(-2f / _envController.MaxEnvironmentSteps);
    }

    public virtual void MoveAgent(ActionSegment<int> act)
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
                bullet.GetComponent<Bullet>().envController = _envController;
                _lastTimeShoot = Time.time;

                AddReward(-0.05f);
                break;
        }
    }
}
