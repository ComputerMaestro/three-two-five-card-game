using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// Enum for the all the suits
public enum Suit: int
{
    Clubs,
    Diamonds,
    Hearts,
    Spades
}

// class to store the card details of the card gameobject
public class Card: MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private int _number;
    [SerializeField] private Suit _suit;
    public PlayerManager playerManagerScript;
    [SerializeField] private int _bucketIndex;      // Keeps track of the position of the card in suit bucket in playerManagerScript.cards

    // Getters and setters
    public int number 
    { 
        get
        {
            return _number;
        }
    }

    public Suit suit 
    {
        get
        {
            return _suit;
        }
    }

    public int bucketIndex
    {
        get
        {
            return _bucketIndex;
        }
    }

    // When card is selected the routine for card selection runs on local player
    public void OnPointerClick(PointerEventData eventData)
    {
        playerManagerScript.CmdCardSelected(_bucketIndex, _suit);
    }

    // Set bucket index for the current card 
    public void SetBucketIndex(int bucketIndex)
    {
        if(playerManagerScript != null)
            _bucketIndex = bucketIndex;
    }
}