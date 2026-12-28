using Mirror;
using Newtonsoft.Json.Bson;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum DebtResolutionMethod
{
    EXCHANGE_NOW,
    WIN_AND_CLEAR_LATER
}

public class DebtResolutionHandler : NetworkBehaviour
{
    public PlayerManager playerManagerScript;

    // Player selection variables
    public GameObject debtResPlayerSelectionBtns;
    public Button firstPlayerSelectionButton;
    public Button secondPlayerSelectionButton;

    public bool isPlayerSelectedForResolution { get; private set; }
    public uint curGainerPlayerId { get; private set; }
    public uint curDebtorPlayerId;

    // Debt Resolution method selection variables
    public GameObject debtResolutionMethodChoice;
    public Button exchangeCardsNowButton;
    public Button giveWonRoundsLaterButton;

    public bool isDebtResolutionMethodSelected { get; private set; }
    public DebtResolutionMethod methodSelected { get; private set; }

    // Variables for input field to get selected exchange card position
    public CardExchangeHandler cardExchangeHandler;

    //private void Start()
    //{
    //    // Current Gainer Player Selection initialization
    //    debtResPlayerSelectionBtns = transform.Find("DebtResPlayerSelectionBtns").gameObject;
    //    firstPlayerSelectionButton = debtResPlayerSelectionBtns.transform.Find("FirstPlayerToSelect").GetComponent<Button>();
    //    secondPlayerSelectionButton = debtResPlayerSelectionBtns.transform.Find("SecondPlayerToSelect").GetComponent<Button>();

    //    // Debt Resolution Method selection initialization
    //    debtResolutionMethodChoice = transform.Find("DebtResolutionMethodChoice").gameObject;
    //    exchangeCardsNowButton = debtResolutionMethodChoice.transform.Find("ExchangeCardNow").GetComponent<Button>();
    //    giveWonRoundsLaterButton = debtResolutionMethodChoice.transform.Find("GiveWonRoundsLater").GetComponent<Button>();

    //    Debug.Log("Start func for Debt Resolution handler completed");
    //}

    //// This will only be called on a client if it is a debtor
    //public void ShowPlayerSelectionButtons(NetworkConnection target, uint firstPlayer, uint secondPlayer)
    //{
    //    isPlayerSelectedForResolution = false;
    //    TargetShowPlayerSelectionButtons(target, firstPlayer, PlayerSingleton.netIdToPositionMap[firstPlayer], secondPlayer, PlayerSingleton.netIdToPositionMap[secondPlayer]);
    //    Debug.Log("Showing Player selection buttons to debtor");
    //}

    //[TargetRpc]
    //public void TargetShowPlayerSelectionButtons(NetworkConnection target, uint firstPlayer, int firstPlayerPosition, uint secondPlayer, int secondPlayerPosition)
    //{
    //    debtResPlayerSelectionBtns.SetActive(true);
    //    firstPlayerSelectionButton.GetComponentInChildren<TextMeshPro>().text = "Player " + firstPlayerPosition;
    //    secondPlayerSelectionButton.GetComponentInChildren<TextMeshPro>().text = "Player " + secondPlayerPosition;
    //    firstPlayerSelectionButton.onClick.AddListener(() => {
    //        Debug.Log("First player selection button clicked");
    //        debtResPlayerSelectionBtns.SetActive(false); 
    //        playerManagerScript.CmdPlayerSelectedForResolution(firstPlayer); 
    //    });
    //    secondPlayerSelectionButton.onClick.AddListener(() => {
    //        Debug.Log("Second player selection button clicked");
    //        debtResPlayerSelectionBtns.SetActive(false); 
    //        playerManagerScript.CmdPlayerSelectedForResolution(secondPlayer); 
    //    });
    //}

    //public void ShowDebtResolutionButtons(NetworkConnection target)
    //{
    //    isDebtResolutionMethodSelected = false;
    //    TargetShowDebtResolutionMethodButtons(target);
    //    Debug.Log("Showing Debt Resolution Method selection buttons to debtor");
    //}

    //[TargetRpc]
    //public void TargetShowDebtResolutionMethodButtons(NetworkConnection target)
    //{
    //    Debug.Log("Showing Buttons to select debt resolution method");
    //    debtResolutionMethodChoice.SetActive(false);
    //    exchangeCardsNowButton.onClick.AddListener(() => {
    //        Debug.Log("Exchange Now button clicked");
    //        debtResolutionMethodChoice.SetActive(false);
    //        playerManagerScript.CmdSelectedDebtResolutionMethod(DebtResolutionMethod.EXCHANGE_NOW);
    //    });
    //    giveWonRoundsLaterButton.onClick.AddListener(() => {
    //        Debug.Log("Win and Give later button clicked");
    //        debtResolutionMethodChoice.SetActive(false);
    //        playerManagerScript.CmdSelectedDebtResolutionMethod(DebtResolutionMethod.WIN_AND_CLEAR_LATER);
    //    });
    //}

    //// Runs on server when a debtor presses button to player selection to resolve debt
    //public void PlayerSelectedForResolution(uint playerId)
    //{
    //    isPlayerSelectedForResolution = true;
    //    curGainerPlayerId = playerId;
    //    Debug.Log("Player with Id: " + playerId + " is selected to resolve debt");
    //}

    //// Runs on server when debtor presses on any button for debt resolution choice
    //public void DebtResolutionMethodSelected(DebtResolutionMethod method)
    //{
    //    isDebtResolutionMethodSelected = true;
    //    methodSelected = method;
    //    Debug.Log(method + " method is selected for debt resolution");
    //}

    //public void InitCardExchangeHandler(bool mandatoryCardsExchange, int numberOfCardsToExchange)
    //{
    //    // Card Exchange Handler
    //    if (cardExchangeHandler == null)
    //    {
    //        Debug.Log("Creating debt resolution handler");
    //        cardExchangeHandler = new CardExchangeHandler(playerManagerScript, this);
    //    }
    //    cardExchangeHandler.Init(mandatoryCardsExchange, numberOfCardsToExchange);
    //    Debug.Log("Card exchange handler initiated");
    //}
}
