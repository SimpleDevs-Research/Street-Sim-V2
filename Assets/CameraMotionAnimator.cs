using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraMotionAnimator : MonoBehaviour
{
    public float moveAngle;
    public float speed;

    public enum TrialType
    {
        Forward,
        Orthogonal,
        RightTurn,
        Circle
    }

    public TrialType type;

    public Vector3 trial1StartPos;
    public Vector3 trial1StartRot;
    public float trial1StartMoveAngle;
    public Vector3 trial2StartPos;
    public Vector3 trial2StartRot;
    public float trial2StartMoveAngle;
    public Vector3 trial3StartPos;
    public Vector3 trial3StartRot;
    public float trial3StartMoveAngle;
    public Vector3 trial4StartPos;
    public Vector3 trial4StartRot;
    public float trial4StartMoveAngle;

    public float trialStartDelay;
    public float trialTime = 10;
    public float counter = 0;
    public bool trialActive = false;

    public float wigglePower = 5;

    public void Start()
    {
        switch (type)
        {
            case TrialType.Forward:
                transform.position = trial1StartPos;
                transform.rotation = Quaternion.Euler(trial1StartRot);
                moveAngle = trial1StartMoveAngle;
                break;
            case TrialType.Orthogonal:
                transform.position = trial2StartPos;
                transform.rotation = Quaternion.Euler(trial2StartRot);
                moveAngle = trial2StartMoveAngle;
                break;
            case TrialType.RightTurn:
                transform.position = trial3StartPos;
                transform.rotation = Quaternion.Euler(trial3StartRot);
                moveAngle = trial3StartMoveAngle;
                break;
            case TrialType.Circle:
                transform.position = trial4StartPos;
                transform.rotation = Quaternion.Euler(trial4StartRot);
                moveAngle = trial4StartMoveAngle;
                break;

        }
    }
    public void FixedUpdate()
    {
        counter += Time.fixedDeltaTime;
        if (counter >= trialStartDelay && !trialActive)
        {
            trialActive = true;
            counter = 0;
        }

        if (trialActive)
        {
            transform.position += (speed * Time.fixedDeltaTime * new Vector3(Mathf.Cos(Mathf.Deg2Rad * (moveAngle-90)), 0, Mathf.Sin(Mathf.Deg2Rad * (moveAngle-90))));
            float t;

            switch (type) 
            {
                case TrialType.Forward:

                    transform.rotation = Quaternion.Euler(new Vector3(trial1StartRot.x, trial1StartRot.y - Mathf.Sin(counter * (Mathf.PI) / 6) * 15, trial1StartRot.z));

                    t = counter / 2f;

                    moveAngle = trial1StartMoveAngle + (Mathf.Cos(t / 3f) / 3f
                              + Mathf.Sin(3f * t) / 4f
                              + Mathf.Cos(2f * t + Mathf.PI / 2f) / 5f
                              + Mathf.Sin(11f * t) / 14f
                              - 0.22f) * wigglePower;

                    break;

                case TrialType.Orthogonal:

                    transform.rotation = Quaternion.Euler(new Vector3(trial2StartRot.x, trial2StartRot.y - Mathf.Sin(counter * (Mathf.PI) / 6) * 15, trial2StartRot.z));

                    t = counter / 2f;

                    moveAngle = 180 + (trial2StartMoveAngle + (Mathf.Cos(t / 3f) / 3f
                              + Mathf.Sin(3f * t) / 4f
                              + Mathf.Cos(2f * t + Mathf.PI / 2f) / 5f
                              + Mathf.Sin(11f * t) / 14f
                              - 0.22f) * wigglePower);

                    break;

                case TrialType.RightTurn:

                    transform.rotation = Quaternion.Euler(new Vector3(trial3StartRot.x, trial3StartRot.y - Mathf.Sin(counter * (Mathf.PI) / 6) * 2, trial3StartRot.z));

                    t = counter / 2f;

                    moveAngle = 180 + (trial3StartMoveAngle + (Mathf.Cos(t / 3f) / 3f
                              + Mathf.Sin(3f * t) / 4f
                              + Mathf.Cos(2f * t + Mathf.PI / 2f) / 5f
                              + Mathf.Sin(11f * t) / 14f
                              - 0.22f) * wigglePower);

                    trial3StartMoveAngle = Mathf.MoveTowardsAngle(trial3StartMoveAngle, -90, (Time.fixedDeltaTime * 60)/8);
                    trial3StartRot.y = Mathf.MoveTowardsAngle(trial3StartRot.y, 90, (Time.fixedDeltaTime * 60) / 8);
                    break;
            }

            transform.position += (speed * Time.fixedDeltaTime * new Vector3(Mathf.Cos(Mathf.Deg2Rad * (moveAngle - 90)), 0, Mathf.Sin(Mathf.Deg2Rad * (moveAngle - 90))));


            if (counter >= trialTime)
            {
            #if UNITY_EDITOR
                // Exits Play Mode inside the Unity Editor
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                // Closes the application in a standalone build (Windows, Mac, Android, etc.)
                Application.Quit();
            #endif

            }
        }
    }

}
