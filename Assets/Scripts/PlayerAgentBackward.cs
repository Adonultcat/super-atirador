using Unity.MLAgents.Actuators;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAgentBackward : PlayerAgent
{
    public override void MoveAgent(ActionSegment<int> act)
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
            case 4:  // Move backward
                transform.position -= transform.forward * +_moveSpeed * Time.deltaTime;
                break;
        }

        switch (act[1])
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
        else if (Keyboard.current.downArrowKey.isPressed)
        {
            discreteActionsOut[0] = 4;
        }


        if (Keyboard.current.spaceKey.isPressed)
        {
            discreteActionsOut[1] = 1;
        }
    }
}
