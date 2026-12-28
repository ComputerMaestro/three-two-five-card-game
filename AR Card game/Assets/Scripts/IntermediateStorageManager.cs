using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IntermediateStorageManager : MonoBehaviour
{
    public static IntermediateStorageManager Instance { get; private set; }

    // Flag to indicate whether some data has been saved or not in storage manager, false only if this is the first game
    public bool storageManagerUsed { get; private set; } = false;

    // Records the sequence in which players were assigned position during position selection
    public NetworkConnection[] playerSequence = new NetworkConnection[3];

    // Debt resolution data
    [SerializeField] public List<uint> previousGameGainers;                           // It is like a queue, keeps the player who is going to get next gain point at 0th position
    [SerializeField] public bool aredebtsResolved;                                    // Supreme flag to tell whether all the debts are resolved or not
    [SerializeField] public int[] previousDebtPointsValues = new int[3];              // Stores the previousDebtPoints variable value of each player for next game
    [SerializeField] public int[] mandatoryCardExchangesValues = new int[3];          // Stores the mandatoryCardExchanges variable value of each player for next game

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            aredebtsResolved = true;                            // This is needed to avoid running debt resolution in first game
            DontDestroyOnLoad(gameObject);
        }
        else 
        {
            Destroy(gameObject);
        }
    }

    // Save state of PlayerSingleton for next game
    public void SaveState()
    {
        Debug.Log("Saving previous game data");

        PlayerManager player;
        for(int i = 0; i < 3; i++)
        {
            player = PlayerSingleton.playerManagerScripts[i];

            // saving connections because these are not going to change even after scene reload
            playerSequence[i] = player.connectionToClient;
            previousDebtPointsValues[i] = player.previousDebtPoints;
            mandatoryCardExchangesValues[i] = player.mandatoryCardExchanges;
        }
        previousGameGainers = PlayerSingleton.previousGameGainers;
        aredebtsResolved = PlayerSingleton.areDebtsResolved;

        storageManagerUsed = true;

        Debug.Log("Save previous game data");
    }

    // Load data saved in previous game
    public void LoadState()
    {
        if(storageManagerUsed)
        {
            Debug.Log("Loading previous game data");

            for (int i = 0; i < 3; i++)
            {
                PlayerSingleton.playerPositions[i] = playerSequence[i].identity.gameObject;
                PlayerSingleton.playerManagerScripts[i] = playerSequence[i].identity.gameObject.GetComponent<PlayerManager>();
                PlayerSingleton.playerManagerScripts[i].previousDebtPoints = previousDebtPointsValues[i];
                PlayerSingleton.playerManagerScripts[i].mandatoryCardExchanges = mandatoryCardExchangesValues[i];
                PlayerSingleton.netIdToPositionMap[PlayerSingleton.playerManagerScripts[i].netId] = i;
            }

            PlayerSingleton.previousGameGainers = previousGameGainers;
            PlayerSingleton.areDebtsResolved = aredebtsResolved;

            Debug.Log("Load previous game data");
        }
    }
}
