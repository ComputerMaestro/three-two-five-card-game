using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using UnityEngine;
using UnityEngine.Analytics;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PlayerManager : NetworkBehaviour
{
    public GameObject playerCanvas;                         // playerCanvas to show the cards for the local player
    public GameObject playerArea;                           // playerArea is the panel on playerCanvas where his cards will be visible
    public GameObject deckPrefab;                           // deck prefab for spawning, used for only host local player
    public GameObject positionSelectionsButtonsPrefab;      // canvas with three buttons to select the position
    public GameObject debtResolutionPrefab;                 // canvas which will overlap everything on screen while resolving debt
    public GameObject intermediateStorageManagerPrefab;           // intermediate storage manager prefab , will be used only on first game since it is singleton

    public Deck deck;                                       // reference to the deck class for the deck

    private List<List<Card>> cards;                         // Holds the cards in the buckets for the their respective suits

    // Position selection
    [SerializeField] private Button[] buttons;

    public GameObject wonRoundPacksArea;                   // Keeps all the cards won by the player during previous rounds

    // Variables for Debt resolution
    /* Keeps track of the difference between rounds won and thresold rounds ,
     * thresold refer to the least number of rounds player has to win to avoid any debt (5, 3, or 2) */
    public int diffFromDebtThreshold;

    // positive => won more rounds than needed in previous game, negative => couldn't win enough rounds in previous game
    public int previousDebtPoints;

    /* If any player couldn't repay debt points then that player will have to let the gainer player
    * select these number of cards atleast before starting of new game */
    public int mandatoryCardExchanges;

    public GameObject DebtResolutionCanvas;
    private DebtResolutionHandler debtResolutionHandler;

    // This is needed for next game , when scene reloads 
    [SyncVar]
    public bool storageManagerUsed;

    private void Awake()
    {
        // When a client joins
        PlayerSingleton.numOfPlayers++;

        if(isServer)
        {
            DontDestroyOnLoad(this.gameObject);
        }
    }

    private void OnDestroy()
    {
        // When a client leaves
        PlayerSingleton.numOfPlayers--;
    }

    public override void OnStartLocalPlayer() 
    {
        if(isServer)
        {
            //Initializing IntermediateStorageManager
            PlayerSingleton.intermediateStorageManager = GameObject.Find("IntermediateStorageManager").GetComponent<IntermediateStorageManager>();

            // Spawing Deck game object on the server
            GameObject go = Instantiate(deckPrefab);
            NetworkServer.Spawn(go);

            // Spawing debtResolutionPrefab on the server
            GameObject drh = Instantiate(debtResolutionPrefab);
            NetworkServer.Spawn(drh);

            // Position selection will only be used when this is first game
            if (!PlayerSingleton.intermediateStorageManager.storageManagerUsed)
            {
                Debug.Log("spawning position selection canvas");
                // Spawing PositionSelectionCanvas on the server
                GameObject psb = Instantiate(positionSelectionsButtonsPrefab);
                NetworkServer.Spawn(psb);
            }
        }
        Debug.Log("On start local player completed : " + netId);
    }

    private void Start()
    {
        Debug.Log("Player Start: " + netId);

        deck = GameObject.FindGameObjectWithTag("Deck").GetComponent<Deck>();

        playerCanvas = transform.GetChild(0).gameObject;
        playerArea = playerCanvas.transform.GetChild(0).gameObject;
        wonRoundPacksArea = playerCanvas.transform.GetChild(2).gameObject;
        playerCanvas.SetActive(false);

        cards = new List<List<Card>> {
                new List<Card>(),
                new List<Card>(),
                new List<Card>(),
                new List<Card>()
            };

        Debug.Log("Completed common init, netid: " + netId+" . Is local player: "+isLocalPlayer);
        if (isLocalPlayer)
        {
            Debug.Log("starting local player initialization");
            // Setting table area of local player to be same for all
            PlayerSingleton.tableArea = playerCanvas.transform.GetChild(1).gameObject;

            // Setting message area for the player to be same for all playerobject within a client
            Text[] UIcomponents = playerCanvas.transform.GetChild(3).GetComponentsInChildren<Text>();
            PlayerSingleton.messageTextUI = UIcomponents[0];
            PlayerSingleton.wonRoundsTextUI = UIcomponents[1];
            PlayerSingleton.trumpSuitTextUI = UIcomponents[2];

            if (isServer)
            {
                // Initializing variables specific to server
                PlayerSingleton.isNewRound = true;
                PlayerSingleton.currentPlayerIndex = 0;
                PlayerSingleton.roundWinnerIndex = 0;
                PlayerSingleton.cardsDealt = new Card[3];
                PlayerSingleton.wonRoundsCount = new int[3] { 0, 0, 0};
                PlayerSingleton.roundsRemaining = 10;                    // initialize number of rounds to 10
                Debug.Log("Initialized all server variables in PlayerSingleton");
                // Starting coroutine for cards distribution from deck for each local player
                StartCoroutine(CardsDistributionRoutine());
            }
        }
        Debug.Log("Completed start for player: " + netId);
    }

    //  called for first game while selecting  positions
    [ClientRpc]
    public void RpcSetupPositionSelection()
    {
        Debug.Log("setting up position selection in netid: " + netId);
        buttons = new Button[3];
        buttons[0] = GameObject.Find("First").GetComponent<Button>();
        buttons[1] = GameObject.Find("Second").GetComponent<Button>();
        buttons[2] = GameObject.Find("Third").GetComponent<Button>();

        if (isLocalPlayer)
        {
            Debug.Log("Adding click listener for position selection buttons");
            // Adding button click listeners for every local player,
            // so that whenever button click event it will call command to sync across all clients
            buttons[0].onClick.AddListener(() => CmdPositionSelection(0));
            buttons[1].onClick.AddListener(() => CmdPositionSelection(1));
            buttons[2].onClick.AddListener(() => CmdPositionSelection(2));
        }
    }

    [TargetRpc]
    public void TargetInitializeDebtResolutionHandler(NetworkConnection target)
    {
        if(isLocalPlayer)
        {
            // Initialising debt resolution related variables for each local player
            DebtResolutionCanvas = GameObject.Find("DebtResolution(Clone)");
            debtResolutionHandler = DebtResolutionCanvas.GetComponent<DebtResolutionHandler>();
            debtResolutionHandler.playerManagerScript = this;
            DebtResolutionCanvas.transform.GetChild(0).gameObject.SetActive(false);
        }
    }

    // Initial cards distribution routine
    IEnumerator CardsDistributionRoutine()
    {
        Debug.Log("Waiting for all three players to join");
        while (PlayerSingleton.numOfPlayers < 3) { yield return null; }

        if (PlayerSingleton.intermediateStorageManager.storageManagerUsed)
        {
            yield return null;      // for letting the players to initialize the variables properly before syncing
            Debug.Log("Loading Data from intermediate storage manager");
            PlayerSingleton.intermediateStorageManager.LoadState();
            RpcSyncPlayerSingletonPlayerSequence(PlayerSingleton.playerManagerScripts[0].netId, PlayerSingleton.playerManagerScripts[1].netId, PlayerSingleton.playerManagerScripts[2].netId);
            yield return null;
        }

        Debug.Log("Initiated RPC for position selection");
        PlayerManager player;
        foreach (GameObject go in GameObject.FindGameObjectsWithTag("Player"))
        {
            player = go.GetComponent<PlayerManager>();
            if (!PlayerSingleton.intermediateStorageManager.storageManagerUsed)
            {
                player.RpcSetupPositionSelection();
            }
            player.TargetInitializeDebtResolutionHandler(player.connectionToClient);
        }
        yield return null;

        Debug.Log("Started Cards Distribution Routine");
        while (PlayerSingleton.playerPositions[0] == null || PlayerSingleton.playerPositions[1] == null || PlayerSingleton.playerPositions[2] == null) { yield return null; }

        Debug.Log("Positions selected");

        Debug.Log("Network destroy called. net id: " + netId);
        NetworkServer.Destroy(GameObject.FindGameObjectWithTag("Position Selection Canvas"));

        Debug.Log("Distritbuing 5 cards. Net id: " + netId);
        deck.RpcCardsDistribution(5);
        yield return null;      // This is to synchronize the rpc calls in all the clients before we remove cards from the deck on server
        deck.RemoveCards(15);

        Debug.Log("card dist rpc" + netId);
        foreach (List<Card> l in cards)
        {
            foreach (Card c in l)
            {
                Debug.Log(c.number + c.suit);
            }
        }
        
        Debug.Log("Waiting for trump selection completion. net id: " + netId+" "+PlayerSingleton.isTrumpSelected);
        while (!PlayerSingleton.isTrumpSelected) { yield return null; }

        Debug.Log("Distritbuing 3 cards. Net id: " + netId+" "+ PlayerSingleton.numOfPlayers);
        deck.RpcCardsDistribution(3);
        yield return null;      // This is to synchronize the rpc calls in all the clients before we remove cards from the deck on server
        deck.RemoveCards(9);

        yield return null;

        Debug.Log("Distritbuing 2 cards. Net id: " + netId);
        deck.RpcCardsDistribution(2);
        yield return null;      // This is to synchronize the rpc calls in all the clients before we remove cards from the deck on server
        deck.RemoveCards(6);

        // Starting Coroutine for Debt Resolution
        if (!PlayerSingleton.areDebtsResolved)
        {
            Debug.Log("Debt not resolved. Entering debt resolution coroutine");
            StartCoroutine(DebtResolutionRoutine());
        }
    }

    // Debt Resolution
    IEnumerator DebtResolutionRoutine()
    {
        // Can't proceed with debt resolution until all the cards are distributed
        while (!PlayerSingleton.isTrumpSelected) { yield return null; }

        Debug.Log("Started Debt Resolution");
        DebtResolutionCanvas.gameObject.SetActive(true);

        yield return null;

        DebtResolutionHandler debtResolutionHandler = DebtResolutionCanvas.GetComponent<DebtResolutionHandler>();
        int numPlayersToGain = PlayerSingleton.previousGameGainers.Count;
        Debug.Log("number of gainers: " + numPlayersToGain);

        // loop for every player to find the debtors and start resolution
        PlayerManager player;
        //for (int i=0; i < 3; i++)
        //{
        //    player = PlayerSingleton.playerManagerScripts[i];

        //    if((player.previousDebtPoints < 0) || (player.mandatoryCardExchanges < 0))
        //    {
        //        debtResolutionHandler.curDebtorPlayerId = player.netId;
        //        Debug.Log("Current debtor: " + player.netId);
        //        if (numPlayersToGain == 2)
        //        {
        //            // Show buttons for gainer player selection to resolve debt first
        //            debtResolutionHandler.TargetShowPlayerSelectionButtons(player.connectionToClient, PlayerSingleton.previousGameGainers[0], 
        //                PlayerSingleton.netIdToPositionMap[PlayerSingleton.previousGameGainers[0]], PlayerSingleton.previousGameGainers[1], 
        //                PlayerSingleton.netIdToPositionMap[PlayerSingleton.previousGameGainers[1]]);

        //            while(!debtResolutionHandler.isPlayerSelectedForResolution) { yield return null; }
        //            Debug.Log("Gainer player selected: " + debtResolutionHandler.curGainerPlayerId);
        //        }

        //        // Handling mandatory card exchanges if present
        //        if(player.mandatoryCardExchanges < 0)
        //        {
        //            debtResolutionHandler.InitCardExchangeHandler(true, player.mandatoryCardExchanges * (-1));
        //            while (!debtResolutionHandler.cardExchangeHandler.isExchangeComplete) { yield return null; }
        //            Debug.Log("Completed mandatory card exchange");
        //        }

        //        // Debt resolution method choice for debtor to choose
        //        debtResolutionHandler.TargetShowDebtResolutionMethodButtons(player.connectionToClient);
        //        while(!debtResolutionHandler.isDebtResolutionMethodSelected) { yield return null; }
        //        Debug.Log("Debt resolution handler method selected: " + debtResolutionHandler.methodSelected);

        //        switch(debtResolutionHandler.methodSelected)
        //        {
        //            case DebtResolutionMethod.EXCHANGE_NOW:
        //                while (!debtResolutionHandler.cardExchangeHandler.isExchangeComplete) { yield return null; }
        //                Debug.Log("Exchange complete: " + player.previousDebtPoints);
        //                yield return null;              // this is returned so that Rpc for card exchange get called before moving forward
        //                break;
        //            case DebtResolutionMethod.WIN_AND_CLEAR_LATER:
        //                Debug.Log("Selected Win and clear later method");
        //                break;
        //            default:
        //                Debug.LogError("something went wrong while selecting debt resolution method");
        //                break;
        //        }
        //    }
        //}

        yield return null;

        //while(numPlayersToGain-- > 0)
        //{
        //    if(numPlayersToGain == 1)   // This means one more player is left to resolve debt
        //    {
        //        //debtResolutionHandler.isPlayerSelectedForResolution = false;
        //        while(!debtResolutionHandler.isPlayerSelectedForResolution) { yield return null; }
        //    }
        //}
    }

    // Card selection routine, anytime in game when card is selected this routine will get fire for server for corresponding playerObject
    [Command]
    public void CmdCardSelected(int bucketIndex, Suit suit)
    {
        /* Below condition checks whether Card selected is in correct player Area AND
         * whether it is a newRound (this also takes care of the !isTrumpSelected condition) OR
         * card selected is having suit is suitOfRound OR the player does not have any suitOfRound cards left*/
        Debug.Log("new round " + PlayerSingleton.isNewRound);
        Debug.Log("correct player: " + (PlayerSingleton.playerManagerScripts[PlayerSingleton.currentPlayerIndex].netId == netId));
        Debug.Log("SOR: " + PlayerSingleton.suitOfRound);
        Debug.Log("SOR bucket count zero: " + (PlayerSingleton.playerManagerScripts[PlayerSingleton.currentPlayerIndex].cards[(int)PlayerSingleton.suitOfRound].Count == 0));
        if ((PlayerSingleton.playerManagerScripts[PlayerSingleton.currentPlayerIndex].netId == netId) && 
            (PlayerSingleton.isNewRound || (suit == PlayerSingleton.suitOfRound) || 
            PlayerSingleton.playerManagerScripts[PlayerSingleton.currentPlayerIndex].cards[(int)PlayerSingleton.suitOfRound].Count == 0))
        {
            // To find the Card class for the selected class because Card cannot be sent through networking since it is a Monobehaviour
            Card card = cards[(int)suit][bucketIndex];
            Debug.Log("card selected. " + card.number + card.suit);

            if (!PlayerSingleton.isTrumpSelected)
            {
                PlayerSingleton.isTrumpSelected = true;
                PlayerSingleton.trumpSuit = card.suit;
                Debug.Log("Trump selected. Network id: " + netId + ". Trump is " + card.number + card.suit);
                RpcTrumpSelected(card.suit);
            }
            else
            {
                if (PlayerSingleton.isNewRound)
                {
                    // If current turn is first turn of round than execute this
                    PlayerSingleton.isNewRound = false;
                    PlayerSingleton.suitOfRound = card.suit;
                    Debug.Log("new round started. SOR: " + PlayerSingleton.suitOfRound);

                    // All the cards currently on table should be moved to winning player canvas
                    PlayerSingleton.playerManagerScripts[PlayerSingleton.gainerPlayerIndex].RpcMoveRoundCardsToPlayerSide();
                }
                else
                {
                    // If current turn is second or third turn than execute this, winner of current round is decided here
                    Debug.Log("1");
                    if (card.suit == PlayerSingleton.suitOfRound)
                    {
                        Debug.Log("2");
                        if (PlayerSingleton.cardsDealt[PlayerSingleton.roundWinnerIndex].suit == PlayerSingleton.suitOfRound && (
                            card.number > PlayerSingleton.cardsDealt[PlayerSingleton.roundWinnerIndex].number))
                        {
                            Debug.Log("3");
                            PlayerSingleton.roundWinnerIndex = PlayerSingleton.currentPlayerIndex;
                        }
                    }
                    else if (card.suit == PlayerSingleton.trumpSuit)
                    {
                        Debug.Log("4");
                        if (PlayerSingleton.cardsDealt[PlayerSingleton.roundWinnerIndex].suit == PlayerSingleton.trumpSuit)
                        {
                            Debug.Log("5");
                            if (card.number > PlayerSingleton.cardsDealt[PlayerSingleton.roundWinnerIndex].number)
                            {
                                Debug.Log("6");
                                PlayerSingleton.roundWinnerIndex = PlayerSingleton.currentPlayerIndex;
                            }
                        }
                        else
                        {
                            Debug.Log("7");
                            PlayerSingleton.roundWinnerIndex = PlayerSingleton.currentPlayerIndex;
                        }
                    }
                }

                Debug.Log("card dealt saving");
                // The 'Card' class of cards dealt by each player to table will be stored in cardsDealt array for a particular round
                PlayerSingleton.cardsDealt[PlayerSingleton.currentPlayerIndex] = card;

                // Pass turn to next player
                PlayerSingleton.currentPlayerIndex++;
                PlayerSingleton.currentPlayerIndex %= 3;

                // One turn completed
                PlayerSingleton.turnsCompleted++;

                // If a round is completed
                if(PlayerSingleton.turnsCompleted == 3)
                {
                    PlayerSingleton.roundsRemaining--;      // decrement remaining rounds
                    Debug.Log("Rounds remaining: " + PlayerSingleton.roundsRemaining);
                    PlayerSingleton.turnsCompleted = 0;
                    PlayerSingleton.isNewRound = true;      // initialize for next round
                    PlayerSingleton.currentPlayerIndex = PlayerSingleton.roundWinnerIndex;

                    // If current round winner is in debt from previous game
                    if (PlayerSingleton.playerManagerScripts[PlayerSingleton.roundWinnerIndex].previousDebtPoints < 0)
                    {
                        Debug.Log("Player: "+PlayerSingleton.roundWinnerIndex + " was in debt in last game");
                        PlayerSingleton.wonRoundsCount[PlayerSingleton.previousGameGainers[0]]++;                  // Give the cards to gainer player from previous game
                        PlayerSingleton.playerManagerScripts[PlayerSingleton.previousGameGainers[0]].diffFromDebtThreshold++;
                        PlayerSingleton.playerManagerScripts[PlayerSingleton.previousGameGainers[0]].previousDebtPoints--;
                        PlayerSingleton.gainerPlayerIndex = PlayerSingleton.previousGameGainers[0];
                        PlayerSingleton.playerManagerScripts[PlayerSingleton.roundWinnerIndex].previousDebtPoints++;

                        // Remove above gainer player from the gainer list if previous game debt points have become zero for that player
                        if (PlayerSingleton.playerManagerScripts[PlayerSingleton.previousGameGainers[0]].previousDebtPoints == 0)
                        {
                            PlayerSingleton.previousGameGainers.RemoveAt(0);
                        }
                        else if (PlayerSingleton.previousGameGainers.Count > 1)     // checks if the gainers are 2 or only one, if 2 swap positions
                        {
                            uint temp = PlayerSingleton.previousGameGainers[0];
                            PlayerSingleton.previousGameGainers[0] = PlayerSingleton.previousGameGainers[1];
                            PlayerSingleton.previousGameGainers[1] = temp;
                        }
                    }
                    else
                    {
                        // If current winner does NOT have any debt from previous game
                        PlayerSingleton.wonRoundsCount[PlayerSingleton.roundWinnerIndex]++;
                        PlayerSingleton.playerManagerScripts[PlayerSingleton.roundWinnerIndex].diffFromDebtThreshold++;
                        PlayerSingleton.gainerPlayerIndex = PlayerSingleton.roundWinnerIndex;
                    }

                    //  when the last round is completed
                    if (PlayerSingleton.roundsRemaining == 0)
                    {
                        Debug.Log("All rounds are compeleted");
                        PlayerManager player;
                        // check if all the players have resolved the debt or not
                        PlayerSingleton.areDebtsResolved = true;

                        // Filling `previousGameGainers` list for next game
                        for (uint i = 0; i < 3; i++)
                        {
                            player = PlayerSingleton.playerManagerScripts[i];

                            if (player.previousDebtPoints != 0)
                            {
                                Debug.Log(player.previousDebtPoints + " previousDebtPoints for player: " + player.netId + " are still left");
                                PlayerSingleton.areDebtsResolved = false;
                            }

                            // If player has won extra rounds
                            if (player.diffFromDebtThreshold > 0)
                            {
                                Debug.Log(player.diffFromDebtThreshold + " diffFromDebtThreshold for player: " + player.netId + " are left");

                                // if one player is already there in gainers list
                                if (PlayerSingleton.previousGameGainers.Count == 1)
                                {
                                    // player who has won more rounds will be the first to get gain point in next game
                                    if (PlayerSingleton.playerManagerScripts[PlayerSingleton.previousGameGainers[0]].diffFromDebtThreshold > player.diffFromDebtThreshold)
                                    {
                                        PlayerSingleton.previousGameGainers.Add(i);
                                    }
                                    else
                                    {
                                        PlayerSingleton.previousGameGainers.Insert(0, i);
                                    }
                                }
                                else
                                {
                                    PlayerSingleton.previousGameGainers.Add(i);
                                }
                            } 
                            else if(player.diffFromDebtThreshold < 0)
                            {
                                Debug.Log(player.diffFromDebtThreshold + " diffFromDebtThreshold for player: " + player.netId + " are left");
                                PlayerSingleton.areDebtsResolved = false;
                            }

                            // These will happen irrespective of whether their is some debt or not because if there is no debt then we need to store 0 
                            player.mandatoryCardExchanges = player.previousDebtPoints;
                            player.previousDebtPoints = player.diffFromDebtThreshold;
                            Debug.Log("Completed Debt iter");
                        }

                        Debug.Log("Are debts resolved: " + PlayerSingleton.areDebtsResolved);

                        // Initiate next game
                        Debug.Log("initiating new game");
                        PlayerSingleton.intermediateStorageManager.SaveState();
                        
                        // Reset some variable of PlayerSingleton since this class will not reloaded with scene reload
                        PlayerSingleton.ResetPlayerSingleton();
                        GameObject.Find("NetworkManager").GetComponent<NetworkManager>().ServerChangeScene(SceneManager.GetActiveScene().name);
                    }
                }
                // Call all the clients to put the card on the table from this particular playerObject and to indicate the next player turn
                Debug.Log("calling clients");
                RpcSelectedCardToTable(bucketIndex, suit, PlayerSingleton.roundWinnerIndex);
                if(PlayerSingleton.isNewRound)
                {
                    // If the round is finished then the the rpc will be made to show on winner players screen for this round
                    TargetShowRoundWon(PlayerSingleton.playerManagerScripts[PlayerSingleton.roundWinnerIndex].netIdentity.connectionToClient, true, PlayerSingleton.wonRoundsCount[PlayerSingleton.roundWinnerIndex]);
                }
                else
                {
                    // If round is not finished then the rpc wil be made to the next turn player
                    TargetShowRoundWon(PlayerSingleton.playerManagerScripts[PlayerSingleton.currentPlayerIndex].netIdentity.connectionToClient, false, PlayerSingleton.wonRoundsCount[PlayerSingleton.currentPlayerIndex]);
                }
            }
        }
    }

    [ClientRpc]
    public void RpcSelectedCardToTable(int bucketIndex, Suit suit, uint winnerIndex)
    {
        Debug.Log("Moving selected card to table area. netid: " + netId);
        Card card = cards[(int)suit][bucketIndex];
        RemoveCard(bucketIndex, suit);
        Debug.Log("card " + card.number + card.suit);
        card.playerManagerScript = null;
        Debug.Log("null player script");
        card.transform.SetParent(PlayerSingleton.tableArea.transform);
        Debug.Log("parent set");

        // Show game status to the player
        PlayerSingleton.messageTextUI.text = "Winner Index: " + winnerIndex;
    }

    // move carts to side on display for current player
    [ClientRpc]
    public void RpcMoveRoundCardsToPlayerSide()
    {
        // If one round is complete then all the cards on the table are to be moved to right side
        if (PlayerSingleton.tableArea.transform.childCount > 0)
        {
            Debug.Log(PlayerSingleton.tableArea.transform.childCount);
            for (int i = 0; i < 3; i++)
            {
                Debug.Log("moving round cards from table to player side.");
                PlayerSingleton.tableArea.transform.GetChild(0).SetParent(wonRoundPacksArea.transform);
            }
        }
    }

    // removes card for the cards bucket list for current player
    public void RemoveCard(int bucketIndex, Suit suit)
    {
        Debug.Log("Remove card ");
        cards[(int)suit].RemoveAt(bucketIndex);
        List<Card> suitBucket = cards[(int)suit];
        for(int i = bucketIndex; i < suitBucket.Count; i++)
        {
            // This is needed to modify all bucket index for all the cards after the removed card place
            suitBucket[i].SetBucketIndex(i);
        }
    }

    // Remove card method with position, will be used in card exchange
    public Card RemoveCard(int position)
    {
        // position should always be between 1 and 10 (both inclusive)
        if(position > 0 && position <= 10)
        {
            foreach (List<Card> suitBucket in cards)
            {
                if(position <= suitBucket.Count)
                {
                    Card card = suitBucket[position - 1];
                    RemoveCard(card.bucketIndex, card.suit);
                    Debug.Log("Card removed: ", card);
                    return card;
                } else
                {
                    position -= suitBucket.Count;
                }
            }
        }
        Debug.LogWarning("Some problem since the position exceeded number of cards present with player while removing card");
        return null;
    }

    // Set the trump suit selected to each client and show the selected trump suit to the player screen
    [ClientRpc]
    public void RpcTrumpSelected(Suit suit)
    {
        Debug.Log("Trump selected rpc . showing trump suit.");
        PlayerSingleton.trumpSuitTextUI.text = "Trump Suit: " + suit;
    }

    // Displays either the winner message for the round or indicate player if he/she has next turn on the UI
    [TargetRpc]
    public void TargetShowRoundWon(NetworkConnection conn, bool roundComplete, int roundsWon)
    { 
        if(roundComplete)
        {
            PlayerSingleton.messageTextUI.text = "You Won this Round!!!\nNext Turn is Your's" + PlayerSingleton.messageTextUI.text;
            PlayerSingleton.wonRoundsTextUI.text = "Rounds Won: " + roundsWon;
        }
        else
        {
            PlayerSingleton.messageTextUI.text = "Next Turn is Your's\n" + PlayerSingleton.messageTextUI.text;
        }
    }

    // This command will be sent from local players after initialize themselves

    #region Position Selection

    // Command to set initial player position for all the players
    [Command]
    void CmdPositionSelection(int buttonIndex)
    {
        // check if exactly 3 players have joined or not
        if(PlayerSingleton.numOfPlayers == 3)
        {
            switch(buttonIndex)
            {
                case 0:
                    diffFromDebtThreshold = -5;
                    break;
                case 1:
                    diffFromDebtThreshold = -3;
                    break;
                case 2:
                    diffFromDebtThreshold = -2;
                    break;
                default: 
                    Debug.LogError("error in position selection");
                    break;
            }
            RpcSetPlayerPosition(buttonIndex);
        }
    }

    [ClientRpc]
    void RpcSetPlayerPosition(int buttonIndex)
    {
        PlayerSingleton.playerPositions[buttonIndex] = gameObject;
        PlayerSingleton.playerManagerScripts[buttonIndex] = gameObject.GetComponent<PlayerManager>();
        PlayerSingleton.netIdToPositionMap[PlayerSingleton.playerManagerScripts[buttonIndex].netId] = buttonIndex;

        // If the player is the player who clicked the button then remove all the buttons in the client or
        // else only remove the button clicked
        if (isLocalPlayer)
        {
            foreach(Button button in buttons)
            {
                button.gameObject.SetActive(false);
            }
            playerCanvas.SetActive(true);
        }
        else
        {
            buttons[buttonIndex].gameObject.SetActive(false);
        }
    }

    #endregion

    #region Cards Distribution

    public void InsertCard(Card card)
    {
        int suitIndex = (int)card.suit;
        bool cardInserted = false;
        int siblingIndex = cards.Take(suitIndex).Sum(x => x.Count);
        int bucketIndex = 0;
        for (int i = 0; i < cards[suitIndex].Count; i++)
        {
            if (card.number < cards[suitIndex][i].number)
            {
                cards[suitIndex].Insert(i, card);
                cardInserted = true;
                break;
            }
            siblingIndex++;
            bucketIndex++;
        }
        if (!cardInserted)
            cards[suitIndex].Add(card);
        card.transform.SetParent(playerArea.transform);                           // Setting card parent as the player while distributing
        card.transform.SetSiblingIndex(siblingIndex);
        card.playerManagerScript = this;                                          // Setting playerManagerScript in Card class to current playerManagerScript
        card.SetBucketIndex(bucketIndex);
    }

    #endregion

    #region Debt Resolution

    //[Command]
    //public void CmdPlayerSelectedForResolution(uint playerId) => debtResolutionHandler.PlayerSelectedForResolution(playerId);

    //[Command]
    //public void CmdSelectedDebtResolutionMethod(DebtResolutionMethod method) => debtResolutionHandler.DebtResolutionMethodSelected(method);

    //[Command]
    //public void CmdNumberOfCardsToExchange(int numOfCards)
    //{
    //    int maxDebtorCardsToExchange = 0, maxGainerCardsToExchange = 0, maxCardsToExchange = 0;
    //    for(int i =0; i < 3; i++)
    //    {
    //        if(PlayerSingleton.playerManagerScripts[i].netId == debtResolutionHandler.curDebtorPlayerId)
    //        {
    //            maxDebtorCardsToExchange = PlayerSingleton.playerManagerScripts[i].previousDebtPoints * (-1);
    //        }
    //        else if(PlayerSingleton.playerManagerScripts[i].netId == debtResolutionHandler.curGainerPlayerId)
    //        {
    //            maxGainerCardsToExchange = PlayerSingleton.playerManagerScripts[i].previousDebtPoints;
    //        }
    //    }
    //    maxCardsToExchange = Math.Max(maxDebtorCardsToExchange, maxGainerCardsToExchange);
    //    debtResolutionHandler.cardExchangeHandler.NumberOfCardsToExchangeReceived(numOfCards, maxCardsToExchange);
    //}

    //[Command]
    //public void CmdCardPositionSelectedForExchange(int debtorCardPosition, int gainerCardPosition) => debtResolutionHandler.cardExchangeHandler.ExchangeCards(debtorCardPosition, gainerCardPosition);

    #endregion

    // This function will be used to sync player singleton in clients after intermediateStorageManager loads date to player singleton in server
    [ClientRpc]
    public void RpcSyncPlayerSingletonPlayerSequence(uint first, uint second, uint third)
    {
        uint[] playerSeq = new uint[3] { first, second, third };
        Debug.Log("Loading previous game data");

        NetworkIdentity netIdPlaceholder;
        for (int i = 0; i < 3; i++)
        {
            netIdPlaceholder = NetworkClient.spawned[playerSeq[i]];
            PlayerSingleton.playerPositions[i] = netIdPlaceholder.gameObject;
            PlayerSingleton.playerManagerScripts[i] = netIdPlaceholder.gameObject.GetComponent<PlayerManager>();
            PlayerSingleton.netIdToPositionMap[PlayerSingleton.playerManagerScripts[i].netId] = i;
        }

        Debug.Log("Enabled player canvas for netId: " + netId);
        playerCanvas.SetActive(true);

        Debug.Log("Load previous game data");
    }
}