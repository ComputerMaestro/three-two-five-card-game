using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// This class used to store only the static variables used inside the PlayerManager
// class to sync variable in the player gameobjects in a client
public static class PlayerSingleton
{
    public static int numOfPlayers;
    public static GameObject[] playerPositions;
    public static PlayerManager[] playerManagerScripts;
    public static Dictionary<uint, int> netIdToPositionMap;
    public static GameObject tableArea;                            // tableArea is the panel on playerCanvas where cards dealt during rounds will be visible

    // UI to show info to player
    public static Text messageTextUI;
    public static Text wonRoundsTextUI;
    public static Text trumpSuitTextUI;

    // Start-game
    public static bool isTrumpSelected;

    // Mid-game (Rounds)
    [SerializeField] public static uint roundsRemaining;                        // keeps track of number of round remaining for current game
    [SerializeField] public static Card[] cardsDealt;                           // Collects which cards are dealth during a round
    [SerializeField] public static uint currentPlayerIndex;                     // Keeps track of Player turn and upcoming card position in cardsDealt
    [SerializeField] public static uint roundWinnerIndex;                       // Tells which player is winning the current round
    [SerializeField] public static Suit suitOfRound;                            // Tells what is the starting suit of current round
    [SerializeField] public static Suit trumpSuit;                              // Stores the trump suit for the a particular round  
    [SerializeField] public static bool isNewRound;                             // Sets to true when a new the round starts
    [SerializeField] public static int turnsCompleted;                          // Keeps track of how many players have dealt in particular round
    public static int[] wonRoundsCount;                                         // Keeps track of the number of rounds won by the player
    public static uint gainerPlayerIndex;                                       // Index of player who gets the point for the current round (either winner or gainer player)

    // Debt Resolution
    [SerializeField] public static List<uint> previousGameGainers;              // It is like a queue, keeps the player who is going to get next gain point at 0th index
    [SerializeField] public static bool areDebtsResolved;                       // Supreme flag to tell whether all the debts are resolved or not

    // Intermediate Storage Manager
    public static IntermediateStorageManager intermediateStorageManager;

    // Constructor
    static PlayerSingleton()
    {
        Debug.Log("player singleton initialized");
        numOfPlayers = 0;
        playerPositions = new GameObject[3];
        playerManagerScripts = new PlayerManager[3];
        netIdToPositionMap = new Dictionary<uint, int>();

        previousGameGainers = new List<uint>();
        areDebtsResolved = true;

        isTrumpSelected = false;
    }

    public static void ResetPlayerSingleton()
    {
        Debug.Log("player singleton reset");

        isTrumpSelected = false;
    }
}