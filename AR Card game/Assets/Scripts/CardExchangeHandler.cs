using Mirror;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class CardExchangeHandler : NetworkBehaviour
{
    public PlayerManager playerManagerScript;
    private PlayerManager debtorPlayerManagerScript;
    private DebtResolutionHandler debtResolutionHandler;

    // Variables for input field to get number of cards to exchange
    public GameObject numCardsToExchangeInput;
    private InputField inputFieldForExchangeCardsNum;
    private Button inputEnterButton;
    public bool isExchangeComplete { get; private set; }
    private bool isMandatoryCardExchange;
    public int numOfCardsToExchange { get; private set; }
    private int[] curPositionRandomMap = Enumerable.Range(1, 10).ToArray();

    public GameObject exchangeCardsSelection;
    public InputField debtorCardPositionInput;
    public InputField gainerCardPositionInput;
    public Button cardPositionInputButton;

    //private void Start()
    //{
    //    // Input for number of cards to exchange initialization
    //    numCardsToExchangeInput = transform.Find("NumCardsToExchangeInput").gameObject;
    //    inputEnterButton = numCardsToExchangeInput.transform.Find("InputEnterButton").GetComponent<Button>();
    //    inputFieldForExchangeCardsNum = numCardsToExchangeInput.transform.Find("NumOfCardsInput").GetComponent<InputField>();

    //    // Selection of Position of cards to exchange initialization
    //    exchangeCardsSelection = transform.Find("ExchangeCardSelection").gameObject;
    //    cardPositionInputButton = exchangeCardsSelection.transform.Find("GainerCardPositionInputButton").GetComponent<Button>();
    //    debtorCardPositionInput = exchangeCardsSelection.transform.Find("DebtorCardPostionInput").GetComponent<InputField>();
    //    gainerCardPositionInput = exchangeCardsSelection.transform.Find("GainerCardPositionInput").GetComponent<InputField>();

    //    Debug.Log("Start func for Card exchange handler completed");
    //}

    //public CardExchangeHandler(PlayerManager hostPlayer,  DebtResolutionHandler handler)
    //{
    //    playerManagerScript = hostPlayer;
    //    debtResolutionHandler = handler;
    //}

    //public void Init(bool mandatoryCardsExchange, int numOfCards)
    //{
    //    isMandatoryCardExchange = mandatoryCardsExchange;
    //    isExchangeComplete = false;
    //    debtorPlayerManagerScript = NetworkServer.spawned[debtResolutionHandler.curGainerPlayerId].GetComponent<PlayerManager>();

    //    if (mandatoryCardsExchange)
    //    {
    //        NumberOfCardsToExchangeReceived(numOfCards, numOfCards);
    //    }
    //    else
    //    {
    //        TargetShowInputFieldForNumOfCards(NetworkServer.spawned[debtResolutionHandler.curGainerPlayerId].connectionToClient);
    //        Debug.Log("Showing Input field for number of cards to exchange");
    //    }
    //}

    //[TargetRpc]
    //public void TargetShowInputFieldForNumOfCards(NetworkConnection target)
    //{
    //    Debug.Log("showing input field to get number of cards exchange");
    //    numCardsToExchangeInput.SetActive(true);
    //    inputEnterButton.onClick.AddListener(() => {
    //        Debug.Log("Number of cards button clicked");
    //        numCardsToExchangeInput.SetActive(false);
    //        playerManagerScript.CmdNumberOfCardsToExchange(int.Parse(inputFieldForExchangeCardsNum.GetComponent<Text>().text));
    //    });
    //}

    //public void NumberOfCardsToExchangeReceived(int n, int maxNumberOfCardsCanBeExchange)
    //{
    //    numOfCardsToExchange = n;

    //    if ((numOfCardsToExchange > 0) && (numOfCardsToExchange <= maxNumberOfCardsCanBeExchange))
    //    {
    //        // Create a randomized array of 1 to 10 numbers and map them to the cards position
    //        // This map will be used to get the cards corresponding to number selected by gainer during exchange
    //        var rnd = new System.Random();                  // Random number generator
    //        curPositionRandomMap = curPositionRandomMap.OrderBy(x => rnd.Next()).ToArray();

    //        TargetShowExchangeCardPositionSelection(NetworkServer.spawned[debtResolutionHandler.curGainerPlayerId].connectionToClient);
    //        Debug.Log("Called to show exchange card position selection input field on player: " + debtResolutionHandler.curGainerPlayerId);
    //    }
    //}

    //[TargetRpc]
    //public void TargetShowExchangeCardPositionSelection(NetworkConnection target)
    //{
    //    Debug.Log("Showing exchange card position selection input field");
    //    exchangeCardsSelection.SetActive(true);
    //    cardPositionInputButton.onClick.AddListener(() => {
    //        Debug.Log("Positions selected");
    //        exchangeCardsSelection.SetActive(false);
    //        playerManagerScript.CmdCardPositionSelectedForExchange(int.Parse(debtorCardPositionInput.GetComponent<Text>().text), int.Parse(gainerCardPositionInput.GetComponent<Text>().text));
    //    });
    //}

    //public void ExchangeCards(int debtorCardPosition, int gainerCardPosition)
    //{
    //    //  Get actual card position to exchange with map
    //    int actualDebtorCardPosition = curPositionRandomMap[debtorCardPosition - 1];
    //    Debug.Log("Selected debtor card position: " + debtorCardPosition + " . Actual Card position: " + actualDebtorCardPosition);

    //    // Call exchange on all clients simultaneously
    //    RpcExchangeCardsPositionsSelected(debtResolutionHandler.curDebtorPlayerId, debtResolutionHandler.curGainerPlayerId, actualDebtorCardPosition, gainerCardPosition);

    //    // Complete a exchange
    //    numOfCardsToExchange--;

    //    // decreasing debt after each successful exchange
    //    if(isMandatoryCardExchange)
    //    {
    //        debtorPlayerManagerScript.mandatoryCardExchanges++;
    //    }
    //    else
    //    {
    //        debtorPlayerManagerScript.previousDebtPoints++;
    //    }
        
    //    if(numOfCardsToExchange > 0)
    //    {
    //        TargetShowExchangeCardPositionSelection(NetworkServer.spawned[debtResolutionHandler.curGainerPlayerId].connectionToClient);
    //        Debug.Log("Again started position selection");
    //    } 
    //    else
    //    {
    //        // if no cards left to exchange then exchange is completed
    //        isExchangeComplete = true;
    //    }
    //    Debug.Log("Debt resolved for : " + debtResolutionHandler.curDebtorPlayerId + debtResolutionHandler.curGainerPlayerId + actualDebtorCardPosition + gainerCardPosition);
    //}

    //[ClientRpc]
    //public void RpcExchangeCardsPositionsSelected(uint debtorId, uint gainerId, int actualDebtorCardPosition, int gainerCardPosition)
    //{
    //    Debug.Log("Position for debtor card: " + actualDebtorCardPosition + " . Position of gainer card: " + gainerCardPosition);

    //    PlayerManager debtor = NetworkClient.spawned[debtorId].gameObject.GetComponent<PlayerManager>();
    //    PlayerManager gainer = NetworkClient.spawned[gainerId].gameObject.GetComponent<PlayerManager>();

    //    // Step 1: Remove cards from both players objects
    //    Card debtorCard = debtor.RemoveCard(actualDebtorCardPosition);
    //    Card gainerCard = gainer.RemoveCard(gainerCardPosition);
    //    Debug.Log("Debtor card: " + debtorCard + " . Gainer card: " + gainerCard);

    //    // Step 2: Insert the card to the player packs
    //    debtor.InsertCard(gainerCard);
    //    gainer.InsertCard(debtorCard);
    //    Debug.Log("Cards exchanged");
    //}
}
