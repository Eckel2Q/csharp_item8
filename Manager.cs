// Originally written by Alexander Margotta (AlexanderM-DQ3NMW6V) for personal project
// Refactored for Raven contract work via DataAnnotation
// Task 2: June 25, 2025 5:30pm EST
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/***********************************
************************************
              MANAGER
************************************
************************************/
/*
Game systems often require their own manager (e.x. CombatManager). Here, all managers exist within Manager.cs
The Manager class is a limited, modularized "God object" singleton:
        In order to fulfill strict file compliance, all would-be singleton managers exist within the Manager singleton as non-MonoBehaviour inner classes
        The inner class managers have been designed such that they look like and can be called just like a regular singleton
        However, it is only an illusion: The Manager God object is handling everything under the hood
*/
public class Manager : MonoBehaviour
{
    // The Manager singleton
    public static Manager Instance { get; private set; }

    // Expose the sub-system "singletons"
    public FocusManager Focus { get; private set; }
    public CombatManager Combat { get; private set; }
    public BoardManager Board { get; private set; }

/*********************************
AWAKE / START / UPDATE / INITIALIZE
*********************************/
// Unity methods and intializers
#region AwakeStartUpdateInitialize
    void Awake()
    {
        // Wake up the Manager singleton
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Instantiate and call each system’s Start()
        Focus = new FocusManager();
        Combat = new CombatManager();
        Board = new BoardManager();

        Focus.Start();
        Board.Initialize();
    }

    void Update()
    {
        Focus.Update();
    }
#endregion

/***********************************
************************************
              FOCUS
************************************
************************************/
/*
The Focus system allows for players to click on IHighlightable objects (e.x. Positions or PlayerPieces) to highlight them yellow.
There can only be one focused object at a time, or no focus at all.
Focus is the most important interaction medium for the player.
      Important note: The FocusManager looks for RayCast hits from mouse clicks, which only hit Positions! (Positions are the only objects with 3D Colliders)
      As such, if a Position is occupied, FocusManager frequently delegates to Position. This is for modulairty and scalability reasons.
***********************************
  RIGHT CLICK MODE / MAGENTA MODE
************************************
Magenta mode is a subsystem of the Focus mode. It allows for more refined interaction.
How it works:
    Any focused object can be right-clicked to enter magenta mode, making it "the source" and colored magenta
    From there, other objects can be left-clicked to become 'secondarily focused' and become potential "targets"
    Right-clicking the focused target locks in the interaction
    Different behaviors happen according to the object types:
          ( [Source] -> [Target]: "Interaction" )
          Position -> Position: Create a 1-way connection from source to target. Creating another 1-way in the opposite direction replaces them with a 2-way connection
          Position -> PlayerPiece: No interaction yet
          PlayerPiece -> Position: No interaction yet
          PlayerPiece -> PlayerPiece: No interaction yet
*/
#region FocusManager
    public class FocusManager
    {
        public static FocusManager Instance => Manager.Instance.Focus;

        /***********************************
        ************************************
                  IHIGHLIGHTABLE
        ************************************
        ************************************/
        // Interface for highlightable objects (like Positions, or PlayerPieces)
        public interface IHighlightable
        {
            void SetHighlight(bool isFocusedHere);
            bool CanBeHighlighted();
        }

        // Manually "tinting" any given baseColor with the focusedColor. Associated with IHighlightable
        //    When opacity = 100% then that is just focusedColor
        //    When opacity < 100% then we Lerp between the two values
        public Color GetColorWhenHighlighted(Color baseColor, bool useMagenta = true)
        {
            Color highlightColor = focusedColor; // Default yellow

            // Check if we should use magenta mode color
            if (inRightClickMode && useMagenta)
            {
                highlightColor = rightClickModeColor;
            }

            // If opacity = 100%
            if (highlightColor.a >= 1f)
            {
                return highlightColor;
            }

            Color rgbHighlight = new Color(
                highlightColor.r,
                highlightColor.g,
                highlightColor.b,
                1f
            );

            Color blendedColor = Color.Lerp(
                baseColor,
                rgbHighlight,
                highlightColor.a
            );

            // Restore original base alpha
            blendedColor.a = baseColor.a;
            return blendedColor;
        }


        private Position focusedPosition; // The Position we're focused on
        private IHighlightable focusedObject; // The object we're focused on, which may be different than the Position
        private bool isFocused = false;  // Whether a position is currently focused
        private Color focusedColor; // The highlight color of being focused i.e. the yellow
        // Right click mode AKA "magenta mode"
        private IHighlightable rightClickModeSource; // The source from which we entered magenta mode
        private bool inRightClickMode = false; // Whether or not were in magenta mode
        private Color rightClickModeColor;  // The highlight color of being magenta-ed i.e. the magenta
        private IHighlightable secondFocusedObject; // The second focused object (when in magenta mode)
        private Position secondFocusedPosition; // The Position of the second focused object (when in magenta mode)
        private bool hasSecondFocus = false; // Whether we have a second focus active

        /*********************************
        AWAKE / START / UPDATE / INITIALIZE
        *********************************/
        // Unity methods and intializers
        public void Start()
        {
            focusedPosition = null;
            focusedColor = new Color(1f, 0.92f, 0.016f, 0.9f); // Yellow with 90% opacity
            rightClickModeColor = new Color(1f, 0f, 1f, 0.9f); // Magenta with 90% opacity
            isFocused = false;
            inRightClickMode = false;
        }

        public void Update()
        {
            // Left click
            if (Input.GetMouseButtonDown(0))
            {
                // If not currently in right click mode
                if(!inRightClickMode)
                {
                    DetectFocus(); // Then go ahead to normal focus detection
                }
                // Otherwise we are in right click mode
                else
                {
                    HandleRightClickModeLeftClick(); // Handle left click in magenta mode (for second focus)
                }
            }
            // Right click
            else if (Input.GetMouseButtonDown(1))
            {
                // If not currently in right click mode
                if(!inRightClickMode)
                {
                    EnterRightClickMode();
                }
                // Otherwise we are in right click mode
                else
                {
                    HandleRightClickModeRightClick(); // Handle right click in magenta mode
                }
            }
        }

        // Raycast to detect what the user clicks on
        public void DetectFocus()
        {
            // Raycast to detect clicks on the game world or UI
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            // Check if the click is on a game object (world object)
            if (Physics.Raycast(ray, out hit))
            {
                // Focus on the Position clicked
                Position hitPosition = hit.collider.GetComponent<Position>();
                if (hitPosition != null)
                {
                    HandleFocus(hitPosition); // Before deciding to focus or not, we need to know more about the context
                }
            }
            else
            {
                Unfocus();
            }
        }

        // Handle focusing context, before deciding what to do.
        // This beast of a method is the heart of the whole program.
        private void HandleFocus(Position hitPosition)
        {

            // TOGGLING: The first thing we want to do is look for the toggling case
            if (isFocused && focusedPosition == hitPosition && hitPosition.IsOccupied())
            {
                // If we’re currently highlighting the piece, switch to the tile
                if (focusedObject is PlayerPiece)
                {
                    UpdateHighlightState(focusedObject, false);
                    focusedObject = hitPosition;
                    focusedPosition = hitPosition;
                    UpdateHighlightState(focusedObject, true);
                }
                else // Otherwise we're currently highlighting the tile, so switch to the piece
                {
                    UpdateHighlightState(focusedObject, false);
                    var piece = hitPosition.GetCurrentObject();
                    focusedObject = piece;
                    // focusedPosition stays the same
                    UpdateHighlightState(focusedObject, true);
                }
                return;
            }

            // If we reach here, then we aren't toggling this click and instead go to normal focus handling

            if (!isFocused)
            {
                // First click: Focus the piece if occupied, otherwise the tile
                FocusOn(
                    hitPosition.IsOccupied()
                        ? (IHighlightable)hitPosition.GetCurrentObject()
                        : hitPosition
                );
                return;
            }

            if (focusedPosition == null)
            {
                Debug.LogError("FocusedPosition is null despite isFocused == true");
                return;
            }

            // If we reach here we know isFocused && focusedPosition != hitPosition

            if (focusedPosition == hitPosition)
            {
                // If we are here, we are clicking on the same position, but we're not toggling
                return;
            }

            if (focusedObject is PlayerPiece && focusedPosition.IsOccupied())
            {
              PlayerPiece mover = focusedPosition.GetCurrentObject();
              // Position is empty
              if (!hitPosition.IsOccupied())
              {
                // And the positions are connected
                if(BoardManager.Instance.IsConnected(focusedPosition, hitPosition))
                {
                  // Case: Moving piece to an empty Position
                  Debug.Log($"Moved {mover.name} from {focusedPosition.name} to {hitPosition.name}");
                  focusedPosition.RemovePiece();
                  hitPosition.AssignPiece(mover);
                  FocusOn(hitPosition); // Focus is on old position
                  Unfocus(); // Now unfocus
                }
                else
                {
                  Debug.Log($"Trying to move {mover.name}, but {focusedPosition.name}→{hitPosition.name} isn't connected!");
                }
              }
              // Target position is occupied
              else
              {
                // And the positions are connected
                if(BoardManager.Instance.IsConnected(focusedPosition, hitPosition))
                {
                  // Case: Combat!
                  PlayerPiece attacker = focusedPosition.GetCurrentObject();
                  PlayerPiece defender = hitPosition.GetCurrentObject();
                  Debug.Log($"{attacker.name} is trying to move from {focusedPosition.name} to {hitPosition.name}, but {defender.name} is in the way... Combat!");
                  CombatManager.Instance.InitiateCombat(attacker, defender, hitPosition);
                }
                else
                {
                  Debug.Log($"Trying to move {mover.name}, but {focusedPosition.name}→{hitPosition.name} isn't connected!");
                }
              }
            }

            // Case: Focused Position is empty
            else if (!focusedPosition.IsOccupied())
            {
              // But target Position might not be
              if (hitPosition.IsOccupied())
              {
                // If so, drill down to the PlayerPiece
                PlayerPiece piece = hitPosition.GetCurrentObject();
                FocusOn((IHighlightable)piece);
              }
              else
              {
                // Otherwise focus on tile normally
                FocusOn(hitPosition);
              }
            }
            else
            {
                // We hit this branch when focused on an occupied Position (i.e. we toggled) and click somewhere else
                // So do normal focusing behavior
                IHighlightable newTarget = hitPosition.IsOccupied() ? (IHighlightable)hitPosition.GetCurrentObject() : hitPosition;
                FocusOn(newTarget);
                return;
            }
        }

        // Start right click mode when right-clicking directly on the focused object
        private void EnterRightClickMode()
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out var hit))
            {
                Position pos = hit.collider.GetComponent<Position>();
                // Allow right-click on the tile itself, regardless of occupancy
                if (pos != null && pos == focusedPosition)
                {
                    inRightClickMode = true;
                    rightClickModeSource = focusedObject;
                    UpdateHighlightState(focusedObject, true);
                    return;
                }
            }
            Debug.Log("Right-click ignored (not on focused object)");
        }

        private void ExitRightClickMode()
        {
            inRightClickMode = false;
            rightClickModeSource = null;

            // Clear second focus
            if (hasSecondFocus && secondFocusedObject != null)
            {
                UpdateSecondFocusHighlight(secondFocusedObject, false);
            }
            hasSecondFocus = false;
            secondFocusedObject = null;
            secondFocusedPosition = null;

            Unfocus();
        }

        // Handle left clicks in magenta mode (for second focus)
        private void HandleRightClickModeLeftClick()
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out var hit))
            {
                Position hitPosition = hit.collider.GetComponent<Position>();
                if (hitPosition != null)
                {
                    // Don't allow second focus on the source
                    if (hitPosition == focusedPosition)
                    {
                        Debug.Log("Cannot select source object as the target!");
                        return;
                    }

                    // If we're clicking the same tile again
                    if (hasSecondFocus && hitPosition == secondFocusedPosition)
                    {
                      // And the target is an occupied Position
                      if(hitPosition.IsOccupied())
                      {
                        // Then toggle between Position and PlayerPiece
                        // Remove old highlight
                        UpdateSecondFocusHighlight(secondFocusedObject, false);

                        // Toggle target
                        if (secondFocusedObject is PlayerPiece)
                            secondFocusedObject = hitPosition;
                        else
                            secondFocusedObject = hitPosition.GetCurrentObject();

                        // Reapply highlight
                        UpdateSecondFocusHighlight(secondFocusedObject, true);
                        return;
                      }
                    }

                    // Clear previous highlight
                    if (hasSecondFocus && secondFocusedObject != null)
                        UpdateSecondFocusHighlight(secondFocusedObject, false);

                    // Choose the new object (piece if occupied, else tile)
                    if (hitPosition.IsOccupied())
                        secondFocusedObject = hitPosition.GetCurrentObject();
                    else
                        secondFocusedObject = hitPosition;

                    secondFocusedPosition = hitPosition;
                    hasSecondFocus = true;
                    UpdateSecondFocusHighlight(secondFocusedObject, true);
                }
            }
        }

        // Handle right clicks in magenta mode
        private void HandleRightClickModeRightClick()
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out var hit))
            {
                Position hitPosition = hit.collider.GetComponent<Position>();
                if (hitPosition != null)
                {
                    // Check if right-clicking on the source (exit magenta mode)
                    if (hitPosition == focusedPosition)
                    {
                        ExitRightClickMode();
                        return;
                    }

                    // Check if right-clicking on the second focused object (execute action)
                    if (hasSecondFocus && hitPosition == secondFocusedPosition)
                    {
                        ResolveRightClickModeAction(rightClickModeSource, secondFocusedObject);
                        return;
                    }
                }
            }

            // If we get here, right-click was on background or invalid target
            Debug.Log("Right-click ignored (not on source or second focused object)");
        }

        // Resolve the magenta mode action between source and target
        private void ResolveRightClickModeAction(IHighlightable src, IHighlightable tgt)
        {
            if (src == tgt)
            {
                Debug.Log("Cannot link to self");
                return;
            }

            if (src is Position s && tgt is Position t)
            {
                // Always create 1-way connection, check for upgrade to 2-way
                Manager.Instance.Board.CreateConnection(s, t, false); // Always 1-way initially
            }
            else if (src is PlayerPiece p && tgt is Position t)
            {
                // Goo Creation
                GooData newGoo = new GooData();
                float amount = 10f;
                bool madeGoo = true;

                switch (p.GetPieceType())
                {
                    case PlayerPieceType.Warrior: newGoo.armor = amount; break;
                    case PlayerPieceType.Healer: newGoo.salve = amount; break;
                    case PlayerPieceType.Buffer: newGoo.inspire = amount; break;
                    default: 
                        madeGoo = false;
                        Debug.Log("This class cannot create goo!");
                        break;
                }

                if (madeGoo)
                {
                    t.gooPile.Add(newGoo);
                    Debug.Log($"Created Goo from {p.name} on {t.name}");
                }
            }
            else
            {
                Debug.Log($"Magenta action: {src.GetType().Name} -> {tgt.GetType().Name} (not yet implemented)");
            }
            ExitRightClickMode();
        }

        // Changed from "FocusOnPosition"
        private void FocusOn(IHighlightable target)
        {
            if (focusedObject != null)
            {
                UpdateHighlightState(focusedObject, false);
            }

            focusedObject   = target;
            focusedPosition = target is Position p ? p : ((PlayerPiece)target).GetLocation();
            isFocused       = true;
            UpdateHighlightState(focusedObject, true);
        }

        private void Unfocus()
        {
            if (focusedObject != null)
            {
                UpdateHighlightState(focusedObject, false);
                focusedObject   = null;
                focusedPosition = null;
                isFocused       = false;
            }
        }

        // Public way to ask FocusManager to focus
        public void AskToFocus(Position position)
        {
            HandleFocus(position);
        }

        // Public way to ask FocusManager to unfocus
        public void AskToUnfocus()
        {
            if(focusedPosition != null) // If we are focused
            {
                Unfocus(); // Then unfocus
            }
        }

        // Updates the highlight state of any IHighlightable object
        private void UpdateHighlightState(IHighlightable target, bool isFocused)
        {
            if (target != null && target.CanBeHighlighted())
            {
                target.SetHighlight(isFocused);
            }
        }

        // Update highlight for "second focused" objects with regular yellow highlight (that is, targets focused during Magenta mode)
        private void UpdateSecondFocusHighlight(IHighlightable target, bool isSecondFocused)
        {
            if (target != null && target.CanBeHighlighted())
            {
                if (target is Position pos)
                {
                    var sr = pos.GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        if (isSecondFocused)
                        {
                            // Use regular focus color for second focus
                            Color baseColor = new Color(0.5f, 0.5f, 0.5f, 0.5f); // Position's default color
                            sr.color = GetColorWhenHighlighted(baseColor, false); // false = use yellow, not magenta
                        }
                        else
                        {
                            sr.color = new Color(0.5f, 0.5f, 0.5f, 0.5f); // Reset to default
                        }
                    }
                }
                else if (target is PlayerPiece piece)
                {
                    var sr = piece.GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        if (isSecondFocused)
                        {
                            Color baseColor = piece.GetColor();
                            sr.color = GetColorWhenHighlighted(baseColor, false); // false = use yellow, not magenta
                        }
                        else
                        {
                            piece.UpdateColorByType(); // Reset to default color
                        }
                    }
                }
            }
        }

        /*** 1st Focus ***/
        // Getter for focused Position
        public Position GetFocus()
        {
            if (focusedPosition != null)
            {
              return focusedPosition; // Return what is focused on
            }
            else
            {
              return null; // Or nothing because we're not focused
            }
        }

        // Getter to see if FocusManager is focused
        public bool IsFocused()
        {
            return isFocused;
        }

        /*** Magenta ***/
        // Getter magenta source
        public IHighlightable GetMagentaSource()
        {
            if (inRightClickMode && rightClickModeSource != null)
            {
              return rightClickModeSource; // Return what is magenta-ed on
            }
            else
            {
              return null; // Or nothing because we're not in magenta mode
            }
        }

        // Getter to see if FocusManager is focused
        public bool IsRightClickMode()
        {
            return inRightClickMode;
        }

        /*** 2nd Focus ***/
        // Getter for 2nd focus (when in magenta mode)
        public IHighlightable GetMagentaSecondFocus()
        {
            if (secondFocusedObject != null)
            {
              return secondFocusedObject; // Return what is focused on
            }
            else
            {
              return null; // Or nothing because we're not focused
            }
        }

        // Getter to see if FocusManager is focused
        public bool IsMagentaSecondFocused()
        {
            return hasSecondFocus;
        }

    }
#endregion

#if UNITY_EDITOR
  // ContextMenu action for manually checking where the focus is, data-wise
  [ContextMenu("Tell me the current Focus")]
  private void LogFocus()
  {
      Debug.Log($"Current Focus: {Focus?.GetFocus()?.name ?? "None"}");
  }

  [ContextMenu("Tell me the magenta mode Source")]
  private void LogMagentaSource()
  {
      var src = Focus?.GetMagentaSource() as Component;
      Debug.Log(
          $"Current magenta mode Source: {(src != null ? src.name : "None")}"
      );
  }

  [ContextMenu("Tell me the magenta mode 2nd Focus")]
  private void LogMagentaSecondFocus()
  {
      var tgt = Focus?.GetMagentaSecondFocus() as Component;
      Debug.Log(
          $"Current magenta mode 2nd Focus: {(tgt != null ? tgt.name : "None")}"
      );
  }
#endif


/***********************************
************************************
              COMBAT
************************************
************************************/
/*
Combat makes games interesting!
Combat is initiated when one PlayerPiece (the attacker) is trying to move into a Position occupied by another PlayerPiece (the defender).
Combat rules:
        Combat is one single round - Both pieces take actions that resolve simultaneously (i.e. there is no 'first strike').
        Therefore both, one, or no pieces may die in a combat.
        After the combat round, if the attacker lives and the defender dies, it will move into the contested Position.
        Focus clears after combat, no matter the result.
*/
#region CombatManager
    public class CombatManager
    {
        public static CombatManager Instance => Manager.Instance.Combat;

        public void InitiateCombat(PlayerPiece attacker, PlayerPiece defender, Position targetPosition)
        {
            // Both pieces choose random abilities
            Ability attackerAbility = attacker.GetRandomAbility();
            Ability defenderAbility = defender.GetRandomAbility();

            // Null check
            if(attackerAbility == null || defenderAbility == null)
            {
              Debug.LogError("Either Attacker or Defender has no Abilities!");
              return;
            }

            // Apply abilities simultaneously
            attackerAbility.Activate(attacker, defender);
            defenderAbility.Activate(defender, attacker);

            // Examine aftermath
            bool defenderDied = !defender.IsAlive();
            bool attackerDied = !attacker.IsAlive();

            // First check if the attacker died
            if (attackerDied)
            {
              Debug.Log($"Attacker ({attacker.name}) died");
              attacker.GetLocation().RemovePiece();
              Destroy(attacker.gameObject);
            }

            // Now check if the defender died
            if (defenderDied)
            {
              Debug.Log($"Defender ({defender.name}) died");
              defender.GetLocation().RemovePiece();
              Destroy(defender.gameObject);

                // If attacker survived then move it
                if(!attackerDied)
                {
                  // Make sure to remove the attacker from the old location, or we'll have a "ghost" of the attacker in the old Position
                  attacker.GetLocation().RemovePiece();
                  targetPosition.AssignPiece(attacker);
                  Manager.FocusManager.Instance.AskToFocus(targetPosition);
                }

            }

            // Clear focus after combat resolves
            FocusManager.Instance.AskToUnfocus();
        }
    }
#endregion

/***********************************
************************************
          BOARD MANAGER
************************************
************************************/
/*
The Board Manager has a high-level overview of the game board, essentially understanding the "bigger picture" of the node-graph
As such, it is the main manager for connections/links between Positions
    It is scalable to be able to handle future features that rely on knowing the game board, for example tile effects, or "zones" that span multiple Positions
*/
#region BoardManager
    public class BoardManager
    {
        public static BoardManager Instance => Manager.Instance.Board;

        private Dictionary<(Position, Position), Connection> connections; // A Dictionary of Position-Position 'Connections', which are themselves objects
        private Transform connectionsHierarchyRoot;

        /*********************************
        AWAKE / START / UPDATE / INITIALIZE
        *********************************/
        // Unity methods and intializers
        public void Initialize()
        {
            connections = new Dictionary<(Position, Position), Connection>();

            GameObject rootGO = new GameObject("Connections");
            rootGO.transform.SetParent(Manager.Instance.transform, false);
            connectionsHierarchyRoot = rootGO.transform;
        }

        /***********************************
        ************************************
                    CONNECTION
        ************************************
        ************************************/
        // A private inner class to define connections
        private class Connection
        {
          public Position source;
          public Position target;
          public bool isTwoWay;

          public Connection(Position src, Position tgt, bool twoWay)
          {
              source = src;
              target = tgt;
              isTwoWay = twoWay;
          }
        }

        public void CreateConnection(Position source, Position target, bool isTwoWay)
        {
            if (source == null || target == null || source == target)
            {
                Debug.Log("Invalid link request (null or self-link)");
                return;
            }

            var forwardKey = (source, target);
            var reverseKey = (target, source);

            // Check if reverse connection already exists
            if (connections.ContainsKey(reverseKey))
            {
                // Upgrade existing reverse connection to two-way
                connections[reverseKey].isTwoWay = true;
                Debug.Log($"Upgraded connection to two-way: {source.name} <-> {target.name}");

                // Redraw the connection as two-way (red)
                // First, find and destroy the old connection visual
                Transform oldConnection = connectionsHierarchyRoot.Find($"Connection_{target.name}->{source.name}");
                if (oldConnection != null)
                {
                    Destroy(oldConnection.gameObject);
                }

                // Draw new two-way connection
                bool isActuallyTwoWay = connections[reverseKey].isTwoWay; // Need to requery, data state hasn't updated yet
                DrawConnection(target, source, Color.red, isActuallyTwoWay);
                return;
            }

            // Prevent duplicates of forward connection
            if (connections.ContainsKey(forwardKey))
            {
                Debug.Log($"Link {source.name}→{target.name} already exists");
                return;
            }

            // Create and store new connection (always one-way initially)
            var conn = new Connection(source, target, false);
            connections[forwardKey] = conn;

            // Draw the connection as one-way (cyan)
            DrawConnection(source, target, Color.cyan, isTwoWay);
            Debug.Log($"Created one-way link {source.name}→{target.name}");
        }

        // Helper which returns true if source->target is linked (or both ways if isTwoWay = true)
        public bool IsConnected(Position from, Position to)
        {
            var forwardKey = (from, to);
            var reverseKey = (to, from);

            if (connections.ContainsKey(forwardKey))
                return true;

            if (connections.ContainsKey(reverseKey) && connections[reverseKey].isTwoWay)
                return true;

            return false;
        }

        // Helper for drawing the connection
        private void DrawConnection(Position src, Position dst, Color color, bool isTwoWay)
        {
          // Create the connection GameObject under the source Position
          GameObject newConnection = new GameObject($"Connection_{src.name}->{dst.name}");
          newConnection.transform.SetParent(connectionsHierarchyRoot, false);

          // Configure the LineRenderer
          LineRenderer lr = newConnection.AddComponent<LineRenderer>();
          lr.material = new Material(Shader.Find("Sprites/Default"));
          lr.startWidth = 0.05f;
          lr.endWidth = 0.05f;
          lr.positionCount = 2;
          lr.useWorldSpace = true;

          if (isTwoWay)
          {
              // Two-ways: Solid color at both ends
              lr.startColor = color;
              lr.endColor   = color;
          }
          else
          {
              // One-ways: Fade out toward the target
              lr.startColor = color; // full alpha at source
              lr.endColor   = new Color(color.r, color.g, color.b, 0f); // zero alpha at target
          }

          // Force line to render behind Positions and PlayerPieces
          lr.sortingOrder = -1;

          // Draw from source to target
          lr.SetPosition(0, src.transform.position);
          lr.SetPosition(1, dst.transform.position);
        }
    }
#endregion
}
