using UnityEngine;

public class EnvControllerNoTie : EnvController
{
    void FixedUpdate()
    {
        ResetTimer += 1;
        if (ResetTimer >= MaxEnvironmentSteps && MaxEnvironmentSteps > 0)
        {
            AddBlueReward(-0.5f);
            AddRedReward(-0.5f);
            _blueAgentGroup.GroupEpisodeInterrupted();
            _redAgentGroup.GroupEpisodeInterrupted();
            ResetScene();
        }
    }
}
