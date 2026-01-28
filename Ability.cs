// Originally written by Alexander Margotta (AlexanderM-DQ3NMW6V) for personal project
// Refactored for Raven contract work via DataAnnotation
// Task 2: June 25, 2025 5:30pm EST
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*********************************
      PLAYER PIECE TYPE ENUM
*********************************/
// Enum to describe Abilities
public enum AbilityEnum
{
    Attack,
    Heal,
    BoostAttack,
    Shield,
}

/***********************************
************************************
          ABILITY FACTORY
************************************
************************************/
/*
Helper static class to create and/or add Abilities to PlayerPieces (or other objects in the future)
This class is made distinct for scalability -- In the future, Abilities will be highly dynamic:
    For example, an item or effect may grant a PlayerPiece an Ability, not just Abilities inherent to character class
    Or Abilities may be added to non-PlayerPiece objects like tiles or environment objects
    Or Ablities may even have lives of their own
*/
public static class AbilityFactory
{
    // Accepts a PlayerPiece object and AbilityEnum "description" of the Ability component we would like to create and add to the piece within Unity, return via up-casting
    // Inheritence scheme: Component --> MonoBehaviour --> Ability --> specific abilities
    public static Ability CreateAbilityAndAddComponent(GameObject playerPieceObject, AbilityEnum abilityType)
    {
        switch (abilityType)
        {
            case AbilityEnum.Attack:
                return playerPieceObject.AddComponent<AttackAbility>();
            case AbilityEnum.Heal:
                return playerPieceObject.AddComponent<HealAbility>();
            case AbilityEnum.BoostAttack:
                return playerPieceObject.AddComponent<BoostAttackAbility>();
            case AbilityEnum.Shield:
                return playerPieceObject.AddComponent<ShieldAbility>();
            default:
                return null;
        }
    }
}

/***********************************
************************************
             ABILITY
************************************
************************************/
/*
Abstract class describing base functionality of an ability for later inheritance:
    - AbilityEnum abilityType: Which type this Ability maps to in the enum
    - GetAbilityType(): Public getter for said abilityType
    - Activate(playerPiece, parameters): Logic for what this Ability actually does, unique and specific to each!
          playerPiece = The PlayerPiece activating said Ability
          parameters = Ability may have a target, modifier, no parameters at all, etc.
*/
public abstract class Ability : MonoBehaviour
{
    protected AbilityEnum abilityType;

    public AbilityEnum GetAbilityType()
    {
        return abilityType;
    }

    public abstract void Activate(PlayerPiece playerPiece, params object[] parameters);
}

public class AttackAbility : Ability
{
    private void Awake()
    {
        abilityType = AbilityEnum.Attack; // Set the ability type
    }

    public override void Activate(PlayerPiece playerPiece, params object[] parameters)
    {
        PlayerPiece target = (PlayerPiece)parameters[0];
        int damage = playerPiece.GetAttack();
        target.TakeDamage(damage);
        Debug.Log($"{playerPiece.name} attacks {target.name} for {damage} damage!");
    }


}

public class HealAbility : Ability
{
    private void Awake()
    {
        abilityType = AbilityEnum.Heal; // Set the ability type
    }

    public override void Activate(PlayerPiece playerPiece, params object[] parameters)
    {
        int healAmount = 5;
        playerPiece.ChangeStats(healAmount, 0);
        Debug.Log($"{playerPiece.name} heals for {healAmount} HP!");
    }
}

public class BoostAttackAbility : Ability
{
    private void Awake()
    {
        abilityType = AbilityEnum.BoostAttack; // Set the ability type
    }

    public override void Activate(PlayerPiece playerPiece, params object[] parameters)
    {
        int boostAmount = 5;
        playerPiece.ChangeStats(0, boostAmount);
        Debug.Log($"{playerPiece.name} boost for {boostAmount} AT!");
    }
}

public class ShieldAbility : Ability
{
    private void Awake()
    {
        abilityType = AbilityEnum.Shield; // Set the ability type
    }

    public override void Activate(PlayerPiece playerPiece, params object[] parameters)
    {
        Debug.Log($"{playerPiece.name} shields!");
    }
}
