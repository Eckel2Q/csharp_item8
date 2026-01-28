// Originally written by Alexander Margotta (AlexanderM-DQ3NMW6V) for personal project
// Refactored for Raven contract work via DataAnnotation
// Task 2: June 25, 2025 5:30pm EST
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/*********************************
      PLAYER PIECE TYPE ENUM
*********************************/
// Enum to describe PlayerPiece character classes (called "type" to avoid confusion with "class" keyword)
public enum PlayerPieceType
{
    Chump,
    Warrior,
    Healer,
    Buffer,
}

/***********************************
************************************
           PLAYER PIECE
************************************
************************************/
/*
If Positions on the board are the stage, the Player Pieces are the actors
PlayerPieces have character classes, hp, atk damage value, and a set of abilities they can use
      Character classes have abilities associated with them, like "Heal" or "Buff"
      Every PlayerPiece has access to the base "Attack" ability
*/
public class PlayerPiece : MonoBehaviour, Manager.FocusManager.IHighlightable
{
    private Position location; // Position this piece is sitting on

    public GooData residue = new GooData();

    [SerializeField] private int health = 1; // hp
    [SerializeField] private int attack = 1; // atk damage value

    private PlayerPieceType type; // Type AKA "character class"
    public List<Ability> abilities = new List<Ability>(); // The list of abilities this piece may use

    private Color pieceColor; // Color of the piece, mainly dictated by type/character class
    private SpriteRenderer spriteRenderer; // The Unity SpriteRenderer object


/*********************************
AWAKE / START / UPDATE / INITIALIZE
*********************************/
// Unity methods and intializers
#region AwakeStartUpdateInitialize
    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        Initialize();
    }

    void Start()
    {
        if (health <= 0) health = 1;
        if (attack <= 0) attack = 1;
    }

    public void Initialize()
    {
        AddAbility(AbilityEnum.Attack);
        SetPieceType(PlayerPieceType.Chump);
        SetStats(1,1);
        UpdateColorByType();
    }

    public void Initialize(PlayerPieceType t)
    {
        AddAbility(AbilityEnum.Attack); // Base ability
        SetPieceType(t); // Set class
        UpdateColorByType(); // Give color
    }
#endregion

/*********************************
          IHIGHLIGHTABLE
*********************************/
// IHighlightable marks PlayerPieces as visually highlightable by the FocusManager
#region IHighlightable
    public bool CanBeHighlighted()
    {
        return true;
    }

    public void SetHighlight(bool isFocusedHere)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = isFocusedHere ? Manager.FocusManager.Instance.GetColorWhenHighlighted(pieceColor) : UpdateColorByType();
        }
    }
#endregion

/*********************************
      STATS, STATE, and STATUS
*********************************/
// Methods relating to PlayerPiece's internal data (e.x. hp, atk, location), including getters, setters, and few other helpers
#region StatsStateStatus
    // Setter for internal location data
    public void SetLocation(Position loc)
    {
        location = loc;
    }

    // Getter for location
    public Position GetLocation()
    {
        return location;
    }

    // Setter for character class/type
    public void SetPieceType(PlayerPieceType t)
    {
      type = t;
      ResetAbilities(); // Reset
      AddAbility(AbilityEnum.Attack); // Give base ability
      // Now set other stats according to new class
      switch (t)
      {
          case PlayerPieceType.Warrior:
              SetStats(10, 5);
              AddAbility(AbilityEnum.Shield);
              break;
          case PlayerPieceType.Healer:
              SetStats(8, 2);
              AddAbility(AbilityEnum.Heal);
              break;
          case PlayerPieceType.Buffer:
              SetStats(6, 3);
              AddAbility(AbilityEnum.BoostAttack);
              break;
      }
      UpdateColorByType();
    }

    // Getter for character class/type
    public PlayerPieceType GetPieceType()
    {
      return type;
    }

    // Setter/helper for Color according to character class/type
    public Color UpdateColorByType()
    {
        if (spriteRenderer != null)
        {
            // Find correct color, data-wise
            // Color reference guide:
            // https://docs.unity3d.com/6000.1/Documentation/ScriptReference/Color.html
            switch (type)
            {
                case PlayerPieceType.Chump:
                    pieceColor = new Color(1f, 0.9215687f, 0.8039216f, 1f); // "blanchedAlmond"
                    break;
                case PlayerPieceType.Healer:
                    pieceColor = new Color(0f, 1f, 0.4980392f, 1f); // "springGreen"
                    break;
                case PlayerPieceType.Warrior:
                    pieceColor = new Color(1f, 0.3882353f, 0.2784314f, 1f); // "tomato"
                    break;
                case PlayerPieceType.Buffer:
                    pieceColor = new Color(0f, 0.588f, 0.8679245f, 1f); // Custom color
                    break;
                default:
                    pieceColor = Color.white;
                    break;
            }

            // Apply Residue Tint
            if (residue != null && residue.HasAny())
            {
                Color tint = residue.GetTintColor();
                pieceColor = Color.Lerp(pieceColor, tint, tint.a);
            }

            // Now actually set the color, visually
            spriteRenderer.color = pieceColor;

            // If we happened to be focused on the piece
            if(Manager.FocusManager.Instance.IsFocused() && Manager.FocusManager.Instance.GetFocus() == location)
            {
                // Then reapply the highlight, visually (internal state hasn't changed)
                spriteRenderer.color = Manager.FocusManager.Instance.GetColorWhenHighlighted(pieceColor);
            }
        }
        return pieceColor;
    }

    // Getter for Color
    public Color GetColor()
    {
        return pieceColor;
    }

    // Set stats to exact 'hp' and 'atk' values
    public void SetStats(int hp, int atk)
    {
        health = hp;
        attack = atk;
    }

    // Change stats by a certain amount
    public void ChangeStats(int healthChange, int atkChange)
    {
        health += healthChange;
        attack += atkChange;
    }

    // Getter for hp
    public int GetHealth()
    {
        return health;
    }

    // Getter for atk damage value
    public int GetAttack()
    {
        return attack + Mathf.RoundToInt(residue.inspire);
    }

    // Take damage to hp by parameter 'dmg' amount
    public void TakeDamage(int dmg)
    {
       // Apply Armor (reduce damage)
       int armorRed = Mathf.RoundToInt(residue.armor);
       int damageToTake = Mathf.Max(0, dmg - armorRed);

       if (damageToTake > 0)
       {
           // Apply Salve (Temporary HP)
           int salveVal = Mathf.RoundToInt(residue.salve);
           if (salveVal > 0)
           {
               if (salveVal >= damageToTake)
               {
                   residue.salve -= damageToTake;
                   damageToTake = 0;
               }
               else
               {
                   damageToTake -= salveVal;
                   residue.salve = 0;
               }
               residue.CheckThresholds();
           }
       }
       
       if (damageToTake > 0)
       {
           ChangeStats(-damageToTake, 0);
       }
       UpdateColorByType();
    }

    // Helper for checking if this piece is alive according to hp value
    public bool IsAlive()
    {
        return health > 0;
    }

    // Add ability to existing set of abilities
    public void AddAbility(AbilityEnum abilityToAdd)
    {
        abilities.Add(AbilityFactory.CreateAbilityAndAddComponent(gameObject, abilityToAdd));
    }

    // Set abilities to exact given set of abilities
    public void SetAbilities(List<Ability> abilitiesToSet)
    {
        abilities = abilitiesToSet;
    }

    // Get a random ability from the existing set of abilities
    public Ability GetRandomAbility()
    {
        return abilities[Random.Range(0, abilities.Count)];
    }

    // Remove all existing abilities, create a new empty set
    public void ResetAbilities()
    {
        foreach (Ability ability in abilities)
        {
            Destroy(ability); // Destroy old abilities script objects
        }
        abilities = new List<Ability>(); // Reset abilities to refer to a new list
    }
#endregion

/*********************************
            ACTIONS
*********************************/
// Methods relating to actions based on a PlayerPiece's Abilities
#region Actions
    public void DeclareAction()
    {
        List<Ability> declaredAbilities = PickRandomAbility(); // Or select specific abilities
        List<object[]> parametersList = new List<object[]>(); // Add corresponding parameters for each ability
    }

    private List<Ability> PickRandomAbility()
    {
        List<Ability> randomAbilityList = new List<Ability>();

        if (abilities.Count == 0)
        {
            Debug.LogError("No abilities to pick from!");
            return randomAbilityList; // Return an empty list if there are no abilities
        }

        System.Random random = new System.Random();
        int index = random.Next(abilities.Count);
        randomAbilityList.Add(abilities[index]);
        Debug.Log($"Picking Ability:{abilities[index]}!");
        return randomAbilityList;
    }
#endregion

/*********************************
    UNITY EDITOR INTERACTIVITY
*********************************/
// Unity Editor ContextMenu actions like giving a PlayerPiece a class
#if UNITY_EDITOR
    [ContextMenu("Give Random Class")]
    public void GiveRandomClass()
    {
      PlayerPieceType randomType = PlayerPieceType.Chump; // Default Chump
      // Pick a random character class. Keep picking until it's different from the current character class
      bool flag = true;
      while(flag)
      {
          randomType = PickRandomCharacterType();
          if(randomType != type)
          {
              flag = false;
          }
      }

      // Set new class
      switch (randomType)
      {
        case PlayerPieceType.Warrior:
            SetPieceType(PlayerPieceType.Warrior);
            this.name = "Warrior";
            Debug.Log($"Changed {this.name} at {location.name} into a Warrior");
            return;
        case PlayerPieceType.Healer:
            SetPieceType(PlayerPieceType.Healer);
            this.name = "Healer";
            Debug.Log($"Changed {this.name} at {location.name} into a Healer");
            return;
        case PlayerPieceType.Buffer:
            SetPieceType(PlayerPieceType.Buffer);
            this.name = "Buffer";
            Debug.Log($"Changed {this.name} at {location.name} into a Buffer");
            return;
        case PlayerPieceType.Chump:
            SetPieceType(PlayerPieceType.Chump);
            this.name = "Chump?";
            Debug.Log($"I don't know how, but... {this.name} at {location.name} turned into a Chump?");
            return;
        default:
            Debug.LogError($"Something SERIOUSLY went wrong inside PlayerPiece.GiveRandomClass() for {this.name} at {location.name}");
            return;
      }
      // UpdateColorByType();
    }

    [ContextMenu("Give Warrior Class")]
    public void GiveWarriorClass()
    {
          if(type == PlayerPieceType.Warrior)
          {
              Debug.Log($"PlayerPiece at {location.name} is already a Warrior!");
              return;
          }
          Debug.Log($"Changed {this.name} at {location.name} into a Warrior");
          SetPieceType(PlayerPieceType.Warrior);
          this.name = "Warrior";
          UpdateColorByType();
    }

    [ContextMenu("Give Healer Class")]
    public void GiveHealerClass()
    {
        if(type == PlayerPieceType.Healer)
        {
            Debug.Log($"PlayerPiece at {location.name} is already a Healer!");
            return;
        }
        Debug.Log($"Changed {this.name} at {location.name} into a Healer");
        SetPieceType(PlayerPieceType.Healer);
        this.name = "Healer";
        UpdateColorByType();
    }
    [ContextMenu("Give Buffer Class")]
    public void GiveBufferClass()
    {
        if(type == PlayerPieceType.Buffer)
        {
            Debug.Log($"PlayerPiece at {location.name} is already a Buffer!");
            return;
        }
        Debug.Log($"Changed {this.name} at {location.name} into a Buffer");
        SetPieceType(PlayerPieceType.Buffer);
        this.name = "Buffer";
        UpdateColorByType();
    }

    // Helper for GiveRandomClass(). Returns a random character class
    private PlayerPieceType PickRandomCharacterType()
    {
        PlayerPieceType[] possibleTypes = new PlayerPieceType[]
        {
            PlayerPieceType.Warrior,
            PlayerPieceType.Healer,
            PlayerPieceType.Buffer
        };

        int randomIndex = UnityEngine.Random.Range(0, possibleTypes.Length);
        return possibleTypes[randomIndex];
    }
#endif
}
