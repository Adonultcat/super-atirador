using System.Collections;
using System.Collections.Generic;
using Unity.MLAgents;
using UnityEngine;

public class EnvController : MonoBehaviour
{
    // Classe filha de informações do jogador
    [System.Serializable]
    public class PlayerInfo
    {
        public PlayerAgent Agent;
        [HideInInspector] public Vector3 StartingPos;
        [HideInInspector] public Quaternion StartingRot;
        [HideInInspector] public Rigidbody Rb;
    }


    private SimpleMultiAgentGroup _blueAgentGroup;
    private SimpleMultiAgentGroup _redAgentGroup;

    [SerializeField] private Transform _worldObjectHolder;
    [SerializeField] private Renderer _groundRenderer;

    [HideInInspector] public int CurrentEpisode = 0;
    [HideInInspector] public float BlueCumulativeReward = 0f;
    [HideInInspector] public float RedCumulativeReward = 0f;
    [HideInInspector] public int BlueWins = 0;
    [HideInInspector] public int RedWins = 0;

    // Lista de agentes
    public List<PlayerInfo> AgentsList = new List<PlayerInfo>();

    // Limite de passos DO ENVIRONMENT 
    // Diferente do número de passos de cada agente. Todos tem que acabar juntos.
    [Tooltip("Max Environment Steps")] public int MaxEnvironmentSteps = 25000;

    // Timer do environment
    public int ResetTimer;

    // Configs do chão
    private Color _defaultGroundColor;
    private Coroutine _flashGroundCoroutine;


    private void Start()
    {
        // Inicializa referência útil
        _worldObjectHolder = transform.Find("WorldObjectHolder").transform;

        // Inicializa times
        _blueAgentGroup = new SimpleMultiAgentGroup();
        _redAgentGroup = new SimpleMultiAgentGroup();
        foreach (var item in AgentsList)
        {
            item.StartingPos = item.Agent.transform.localPosition;
            item.StartingRot = item.Agent.transform.localRotation;
            item.Rb = item.Agent.GetComponent<Rigidbody>();
            if (item.Agent.team == Team.Blue)
            {
                _blueAgentGroup.RegisterAgent(item.Agent);
            }
            else
            {
                _redAgentGroup.RegisterAgent(item.Agent);
            }
        }

        if (_groundRenderer != null)
        {
            _defaultGroundColor = _groundRenderer.material.color;
        }

        ResetScene();
    }

    void FixedUpdate()
    {
        ResetTimer += 1;
        if (ResetTimer >= MaxEnvironmentSteps && MaxEnvironmentSteps > 0)
        {
            _blueAgentGroup.GroupEpisodeInterrupted();
            _redAgentGroup.GroupEpisodeInterrupted();
            ResetScene();
        }
    }

    public void ResetBullets()
    {
        // Limpa balas do episódio anterior
        foreach (Transform child in _worldObjectHolder)
        {
            if (child.CompareTag("Bullet"))
            {
                Destroy(child.gameObject);
            }
        }
    }

    public void PlayerKilled(Team killedPlayer)
    {   
        // Adiciono as recompensas por matar um adversário e penalidade por morrer
        if (killedPlayer == Team.Blue)
        {
            AddRedReward(1 - (float)ResetTimer / MaxEnvironmentSteps);
            AddBlueReward(-1);
            RedWins++;
        }
        else if (killedPlayer == Team.Red)
        {
            AddBlueReward(1 - (float)ResetTimer / MaxEnvironmentSteps);
            AddRedReward(-1);
            BlueWins++;
        }

        // Pisco o chão
        if (_groundRenderer != null && ResetTimer != 0)
        {
            Color flashColor = (killedPlayer == Team.Red) ? Color.green : Color.red;

            if (_flashGroundCoroutine != null)
            {
                StopCoroutine(_flashGroundCoroutine);
            }

            _flashGroundCoroutine = StartCoroutine(FlashGround(flashColor, 3.0f));
        }

        // Encerro os episódios de cada agente
        _blueAgentGroup.EndGroupEpisode();
        _redAgentGroup.EndGroupEpisode();

        // Reseto o environment
        ResetScene();

    }

    private void AddBlueReward(float r)
    {
        _blueAgentGroup.AddGroupReward(r);
        BlueCumulativeReward += r;
    }

    private void AddRedReward(float r)
    {
        _redAgentGroup.AddGroupReward(r);
        RedCumulativeReward += r;
    }

    private IEnumerator FlashGround(Color targetColor, float duration)
    {
        float elapsedTime = 0f;

        _groundRenderer.material.color = targetColor;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            _groundRenderer.material.color = Color.Lerp(targetColor, _defaultGroundColor, elapsedTime / duration);
            yield return null;
        }
    }

    public void ResetScene()
    {
        // Reseto a posição dos agentes
        foreach (var item in AgentsList)
        {
            var randomOffset = new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f));
            var randomYaw = Quaternion.Euler(0f, Random.Range(-30f, 30f), 0f);
            item.Agent.transform.localPosition = item.StartingPos + randomOffset;
            item.Agent.transform.localRotation = item.StartingRot * randomYaw;

            item.Rb.linearVelocity = Vector3.zero;
            item.Rb.angularVelocity = Vector3.zero;
        }

        // Reseto as balas
        ResetBullets();

        // Incrementa contagem de episódio
        CurrentEpisode++;

        // Reinicia a recompensa acumulada do episódio
        BlueCumulativeReward = 0f;
        RedCumulativeReward = 0f;

        // Reseto o timer
        ResetTimer = 0;
    }


}
