using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class position : NetworkBehaviour
{
    private void OnDestroy()
    {
        Debug.Log("destroy position");
    }
}
