// Originally written by Alexander Margotta (AlexanderM-DQ3NMW6V) for personal project
// Refactored for Raven contract work via DataAnnotation
// Task 2: June 25, 2025 5:30pm EST
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/***********************************
************************************
              POSITION
************************************
************************************/
/*
Positions are like squares on a chess board, tiles on a floor, hexes on a map, etc.
This game is prefabless, and so Positions have no 'correct shape' of what they should look like! But squares are recommended.
I.e., the board is a node-graph, and Positions are the nodes.
      Positions are IHighlightable and may are may not be occupied by a piece.
      Positions are often delegated by managers for further logic.
*/
public class Position : MonoBehaviour, Manager.FocusManager.IHighlightable
{
    private SpriteRenderer spriteRenderer;
    private Color positionColor; // The color when not focused on

    private PlayerPiece occupiedPiece;  // The PlayerPiece placed in this position
    public GooData gooPile = new GooData();

/*********************************
AWAKE / START / UPDATE / INITIALIZE
*********************************/
// Unity methods and intializers
#region AwakeStartUpdateInitialize
    void Awake()
    {
      spriteRenderer = GetComponent<SpriteRenderer>();
      positionColor = new Color(0.5f, 0.5f, 0.5f, 0.5f); // Semi-transparent gray

      // SpriteRenderer so we can see it
      spriteRenderer = GetComponent<SpriteRenderer>();
      if (spriteRenderer == null)
      {
          spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
      }

      // Collider so RayCasts hit it
      if (GetComponent<Collider>() == null)
      {
          gameObject.AddComponent<BoxCollider>(); // Box shape default
      }

      transform.localScale = new Vector3(1f, 1f, 1f);
      spriteRenderer.color = positionColor;
    }

    void Update()
    {
        // If not focused, update color to reflect Goo changes
        if (Manager.FocusManager.Instance.GetFocus() != this)
        {
             spriteRenderer.color = GetBaseColor();
        }
    }
#endregion

/*********************************
          IHIGHLIGHTABLE
*********************************/
// IHighlightable marks Positions as visually highlightable by the FocusManager
#region IHighlightable
    public bool CanBeHighlighted()
    {
        return true;
    }

    public void SetHighlight(bool isFocusedHere)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = isFocusedHere ? Manager.FocusManager.Instance.GetColorWhenHighlighted(GetBaseColor()) : GetBaseColor();
        }
    }
#endregion

/*********************************
    GETTERS / SETTERS / HELPERS
*********************************/
// Functions relating to a Positions state, occupancy, etc.
#region GettersSettersHelpers
    // Helper to see if this Position is occupied or not
    public bool IsOccupied()
    {
        return occupiedPiece != null;
    }

    public Color GetBaseColor()
    {
        Color baseCol = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        if (gooPile != null && gooPile.HasAny())
        {
             Color tint = gooPile.GetTintColor();
             return Color.Lerp(baseCol, tint, tint.a);
        }
        return baseCol;
    }

  // Get the current object in the position
   public PlayerPiece GetCurrentObject()
   {
     if (occupiedPiece == null)
      {
          Debug.LogWarning($"GetCurrentObject() returning null for position {this}");
      }
             return occupiedPiece; //currentObject
   }

   // Assign a piece to this Position, and all the logic that that entails
    public void AssignPiece(PlayerPiece piece)
    {
        if (IsOccupied())
        {
            Debug.Log($"{this.name} is already occupied!");
            return;
        }

        // Snap the piece to this position, in the Unity scene
        occupiedPiece = piece;
        piece.transform.position = transform.position;
        piece.transform.SetParent(transform);
        // Snap the piece to this Position, in data
        occupiedPiece.SetLocation(this);

        // Goo Interaction
        // 1. Shedding: Piece -> Position
        this.gooPile.Add(piece.residue.SplitHalf());
        
        // 2. Pickup: Position -> Piece
        piece.residue.Add(this.gooPile.SplitHalf());
        
        // Update visuals
        piece.UpdateColorByType();
    }

    // Remove internal data of PlayerPiece on this Position
    public void RemovePiece()
    {
        occupiedPiece = null;
    }
#endregion

/*********************************
    UNITY EDITOR INTERACTIVITY
*********************************/
// Unity Editor ContextMenu actions like spawning a PlayerPiece on this Position
#if UNITY_EDITOR
  // Spawn a Chump
  [ContextMenu("Spawn Chump PlayerPiece on this Position")]
  public void SpawnChumpPlayerPieceOnThisPosition()
  {
      if (IsOccupied())
      {
          Debug.Log($"{this.name} is already occupied!");
          return;
      }

      bool refocusFlag = false;
      if (!Manager.FocusManager.Instance.IsRightClickMode() && Manager.FocusManager.Instance.IsFocused() && Manager.FocusManager.Instance.GetFocus() == this)
      {
          Manager.FocusManager.Instance.AskToUnfocus();  // We unfocus now (before assigning piece, otherwise FocusManager will be confused and try to unfocus from the new piece instead of the Position)
          refocusFlag = true; // Set the flag to true indicating to refocus at the end of the method
      }

      // Make the new GameObject which is to become a new player piece
      GameObject pieceGameObject = new GameObject("Chump");

      // Add sprite so it's visible
      var sr = pieceGameObject.AddComponent<SpriteRenderer>();
      sr.sprite = GetComponent<SpriteRenderer>().sprite;
      pieceGameObject.transform.localScale = new Vector3(0.7f, 0.7f, 1f);

      // Add the PlayerPiece script to the GameObject
      var piece = pieceGameObject.AddComponent<PlayerPiece>();

      // Call PlayerPiece's Initialize method, initialize as Chump
      piece.Initialize(PlayerPieceType.Chump);
      // Assign the piece to this Position
      AssignPiece(piece);

      // If we need to refocus
      if(refocusFlag)
      {
        Manager.FocusManager.Instance.AskToFocus(this);  // Then do it
      }

      Debug.Log($"Spawned new Chump at {this.name}");
  }

  // Delete PlayerPiece here
  [ContextMenu("Delete PlayerPiece on this Position")]
  public void DeletePlayerPieceOnThisPosition()
  {
    if (!IsOccupied())
    {
        Debug.Log($"No PlayerPiece to delete at {this.name}!");
        return;
    }

    PlayerPiece pieceToRemove = GetCurrentObject();
    if (pieceToRemove != null)
    {
        Debug.Log($"Deleted {pieceToRemove} at {this.name}");
        if(Manager.FocusManager.Instance.GetFocus() == this)
        {
          // If we happen to be deleting the PlayerPiece on the same Position we are focused on, then unfocus
          Manager.FocusManager.Instance.AskToUnfocus();
        }
        // Destroy the piece's game object
        Destroy(pieceToRemove.gameObject);
    }
    RemovePiece();
  }
#endif
}
