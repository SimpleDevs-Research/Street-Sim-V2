using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrialPositionNotifier : MonoBehaviour
{
    public int _guid;
    public string _name;
    private bool writes_itself;     // These already add themselves to PedestrianWriter

    private void Awake() {
        _name = this.gameObject.name;
        _guid = this.gameObject.GetInstanceID();
        writes_itself = GetComponent<PedestrianController>() != null || GetComponent<WritePosition>() != null;
    }

    private void LateUpdate() {
        if (PedestrianWriter.current != null && !writes_itself) PedestrianWriter.current.AddPedestrian(Time.frameCount, Time.time, _name, this.transform);
        if (Writer.current != null)
        {
            Debug.Log("writing player");
            Writer.current.UpdatePosition(Time.time, Time.frameCount, _name, _guid, transform.position, transform.forward);
        }
    }
}
