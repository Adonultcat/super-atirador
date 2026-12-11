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

    // Times
    protected SimpleMultiAgentGroup _blueAgentGroup;
    protected SimpleMultiAgentGroup _redAgentGroup;

    // Referências úteis
    [SerializeField] private Transform _worldObjectHolder;
    [SerializeField] private Renderer _groundRenderer;

    // Variáveis estatísticas para GUI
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
    [HideInInspector] public int ResetTimer;

    // Configs do chão
    private Color _defaultGroundColor;
    private Coroutine _flashGroundCoroutine;

    // Variáveis de config do environment
    [Header("Defaults (usados quando não há treino rodando) - Configs de criação de mapa")]
    [SerializeField] private bool _randomSpawnDefault = true; // Se o spawn dos players é aleatório
    private bool _randomSpawn;
    [SerializeField] private int _obstacleLayoutDefault = -1; // Layout de obstáculos (-1 = Randomizados, 0 = Sem, 1,2,... = Layouts fixos)
    private int _obstacleLayout;
    [SerializeField] private int _maxSpawnTries = 30;
    [SerializeField] private LayerMask _blockingMask;           // layers Wall + Obstacle (NÃO o chão)
    private GameObject[] _layouts;

    private EnvironmentParameters _envParams;




    private void Start()
    {
        // Inicializa referências
        _worldObjectHolder = transform.Find("WorldObjectHolder").transform;
        _envParams = Academy.Instance.EnvironmentParameters;
        _blockingMask = LayerMask.GetMask("Wall");

        // Inicializa layouts
        Transform LayoutsRoot = transform.Find("ObstacleLayouts");
        _layouts = new GameObject[LayoutsRoot.childCount];
        for(int i=0;i<LayoutsRoot.childCount;i++)
        {
            _layouts[i] = LayoutsRoot.Find("Layout" + i).gameObject;
            _layouts[i].SetActive(false);
        }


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

    protected void AddBlueReward(float r)
    {
        _blueAgentGroup.AddGroupReward(r);
        BlueCumulativeReward += r;
    }

    protected void AddRedReward(float r)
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
        // Inicializa configs
        _randomSpawn = _envParams.GetWithDefault("random_spawn", _randomSpawnDefault ? 1f : 0f) > 0.5f;
        _obstacleLayout = Mathf.RoundToInt(_envParams.GetWithDefault("obstacle_layout", _obstacleLayoutDefault));

        // Posiciono meu layout de obstáculos
        ResetObstacles();
        PlaceObstacles();
        Physics.SyncTransforms();

        // Reseto a posição dos agentes
        foreach (var item in AgentsList)
        {
            if (_randomSpawn)
            {
                var randomPos = FindFreeSpawn(item); 
                var randomYaw = Quaternion.Euler(0f, Random.Range(-30f, 30f), 0f);
                item.Agent.transform.localPosition = randomPos;
                item.Agent.transform.localRotation = item.StartingRot * randomYaw;
            }
            else
            {
                item.Agent.transform.localPosition = item.StartingPos;
                item.Agent.transform.localRotation = item.StartingRot;
            }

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
    private void PlaceObstacles()
    {
        switch(_obstacleLayout)
        {
            case -4: // Layouts fáceis
                //Debug.Log("Está Fácil");
                _layouts[Random.Range(0, 4)].SetActive(true);
                break;
            case -3:  // Layouts difíceis
                _layouts[Random.Range(4, _layouts.Length)].SetActive(true);
                break;
            case -2:  // Qualquer layout
                _layouts[Random.Range(0, _layouts.Length)].SetActive(true);
                break;
            case -1:
                break;
            default:
                _layouts[_obstacleLayout].SetActive(true);
                break;
        }
    }

    private void ResetObstacles()
    {
        for(int i=0;i<_layouts.Length;i++)
        {
            _layouts[i].SetActive(false);
        }
    }

    private Vector3 FindFreeSpawn(PlayerInfo item)
    {
        for(int i=0;i<_maxSpawnTries;i++)
        {
            // Azul na metade de z negativo, vermelho na de z positivo
            float minZ = item.Agent.team == Team.Blue ? -4f : 1f;
            float maxZ = item.Agent.team == Team.Blue ? -1f : 4f;

            var localRandomPos = new Vector3(Random.Range(-4f, 4f), item.StartingPos.y, Random.Range(minZ, maxZ));
            var globalRandomPos = transform.TransformPoint(localRandomPos);

            // Verifica se teve colisão antes de posicionar
            if (!Physics.CheckBox(globalRandomPos, new Vector3(0.5f, 0.5f, 0.5f) * 1.1f, Quaternion.identity, _blockingMask)) 
                return localRandomPos;
        }

        // Fallback
        return item.StartingPos;
    }
}
