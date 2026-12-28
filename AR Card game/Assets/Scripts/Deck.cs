using Mirror;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Deck : NetworkBehaviour
{
    public SyncList<int> cardsShuffledIndices = new SyncList<int>();        // Used to sync the random sequence of shuffled card across all clients
    [SerializeField] private List<Card> cards = new List<Card>();                             // Contains the references to the Card classes of the actual card gameobjects in hierarchy

    private void Awake()
    {
        // Initializing the cards and cardsShuffledIndices
        foreach(Transform card in transform)
        {
            cards.Add(card.GetComponent<Card>());
        }

        shuffle(1);
    }

    // Generate a randomly shuffled array of number from 0 to numberofcards in deck and stores it in cardsShuffledIndices
    public void shuffle(int numOfTimesToShuffle)
    {
        var rnd = new System.Random();                  // Random number generator
        List<int> temp = Enumerable.Range(0, transform.childCount).ToList();
        while (numOfTimesToShuffle-- > 0)
        {
            temp = temp.OrderBy(x => rnd.Next()).ToList();
        }

        for(int i = 0; i < cards.Count; i++)
        {
            if(i < cardsShuffledIndices.Count)
            {
                cardsShuffledIndices[i] = temp[i];
            }
            else
            {
                cardsShuffledIndices.Add(temp[i]);
            }
        }
    }

    // Rpc to the deck of the all the client to distribute cards to each player object in that client
    [ClientRpc]
    public void RpcCardsDistribution(int numberOfCardsToDist)
    {
        int nextCardIndex = 0;
        foreach (PlayerManager playerManagerScript in PlayerSingleton.playerManagerScripts)
        {
            for (int i = 0; i < numberOfCardsToDist; i++, nextCardIndex++)
            {
                Card cardScript = GetCardAt(nextCardIndex);
                playerManagerScript.InsertCard(cardScript);
                Debug.Log("card number: " + cardScript.number + " , card suit: " + cardScript.suit + " , sibling index: " + cardScript.transform.GetSiblingIndex());
            }
        }
    }

    // Helper functions which returns the "Card" class of the card at the index given by "cardsShuffledIndices[index]"
    public Card GetCardAt(int index)
    {
        return cards[cardsShuffledIndices[index]];
    }

    // Removes first n cards from the deck , i.e. removing from the cardsShuffledIndices sync list
    public void RemoveCards(int n)
    {
        while(n-- > 0)
        {
            cardsShuffledIndices.RemoveAt(0);
        }
    }
}
