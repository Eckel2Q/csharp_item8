# FocusGame Codebase by Alexander Margotta (AlexanderM-DQ3NMW6V)  
Originally written for a personal project.  
Rewritten for Raven, DataAnnotation contract work --> *"Raven - Coding - Upload a Codebase, Create Criteria & Evaluate Two Model Responses (06/22/25-LTV)"*  

Task 1: Started June 24, 2025 5:30pm EST  
Task 2: Started June 25, 2025 5:30pm EST
  

## PROJECT OVERVIEW  

This is a prefab-free 2D Unity project. It is a digital playground designed to test the models on state-driven interactions.  

The codebase is derived from a personal project of mine: Stripped-down from the original project, repurposed for this contract work, and extended since working on a previous opening of this same job. The codebase is designed to be easy to install.  
  
The functionality is centered on 
- `Position` objects (which are like tiles on a game board)
- `PlayerPiece` objects (which are pieces that occupy those tiles)
- The 'Focus' system (which allows the `Positions` and `PlayerPieces` to be selected with mouse clicks).  

The rest extends from these basic systems.   

 **All interactivity is with the mouse and through Unity Editor's context menu during runtime.** 

The secondary systems included in this version are
- Movement
- Combat
- Right-click mode AKA *"Magenta mode"*
 
  
---  


## HOW TO "INSTALL"

### __1. Make a 2D Unity project__


### __2. Add one `Manager` GameObject__
*(A GameObject with the __`Manager.cs` script__ attached)*  

RECOMMENDED:  
 `GameObject -> Create Empty`, name it "Manager", apply the `Manager.cs` script in the Inspector.  

  *It is a singleton (make only one).*
  
  
### __3. Add one or more `Position` GameObjects__ 
*(Any GameObject with a __2D SpriteRenderer__, a __3D Collider__, and the __`Position.cs` script__ attached)*   

RECOMMENDED:   
- Create a 2D Object
  * Any shape works, but square recommended (`GameObject -> 2D Object -> Sprite -> Square`)  
- Add a 3D BoxCollider 
  * __It MUST be a 3D collider!!!__ Again, any shape works but Box recommended.  
- Apply `Position.cs` script in the Inspector.  
- Duplicate a few times, spread them around the scene.
- Name them "Position1", "Position2", "Position3", etc.

*You can have as many Position objects as you would like.*



### **(!! NOTE !! )**  
> All scripts are required in the project in order to work.  
i.e. Make sure to include `Ability.cs`, `PlayerPiece.cs`, etc.

RECOMMENDED:   
In the 'Assets' folder create a new 'Scripts' folder and dump in all `.cs` files  
  
---  


## HOW IT WORKS  
  
### Basic Functionality  
- When "Play" is pressed, all `Position` objects will appear semi-transparent gray.  
- Left-clicking on a `Position` highlights it yellow (indicating focus).  
- Left-clicking on a different `Position` switches focus. 
- Left-clicking on empty space (i.e. the background) will remove focus. 

*Then...*
- `PlayerPieces` can be spawned on top of `Positions`.  
- Left-clicking on an occupied `Position` focuses on the `PlayerPiece` instead. 
- Clicking again on the focused `PlayerPiece` toggles the focus to the underlying `Position`, and vice versa. 

---

### Spawning PlayerPieces  
*During runtime/play mode...*  
**1. Select a `Position` GameObject in the Hierarchy.**  
**2. Select the context menu for the `Position (Script)`**:
  - Locate the `Position (Script)` component in the Inspector. All the way to the right of the "Position (Script)" title there are **3 vertical dots** or a **gear icon** depending on Unity version (this is the "context menu"). Clicking on this produces a dropdown menu.  

**3. At the bottom, choose**:  
   - *"Spawn Chump PlayerPiece On This Position"*
   - *"Delete PlayerPiece On This Position"*
  
*These context menu actions do not require the `Position` to be focused. So you can create `PlayerPieces` on unfocused `Positions`.*  

---

### PlayerPiece Behavior  
- *Under-the-hood*: `PlayerPieces` are not directly clickable (they have no colliders), but are accesed through their `Position`.
- `PlayerPieces` have internal data like hp, atk damage, and most importantly character classes: 


| Class     |  HP/ATK |   Color    |   2nd Ability                 |  
|-----------|---------|------------|-------------------------------|  
| Chump     |  1 / 1  |  Off-White | None                          |  
| Warrior   |  10 / 5 |  Red       | Shield - *Block all damage*   |  
| Healer    |  8 / 2  |  Green     | Heal  - *Heal 5hp*            |  
| Buffer    |  6 / 3  |  Blue      | Buff Atk - *Gain 5atk*        |  
  
*All classes have access to 'Attack' as their 1st ability.*
  
### **(!! NOTE !! )**  
> Give `PlayerPieces` classes via the context menu in `PlayerPiece (Script)`

 --- 

### Movement

- A focused `PlayerPiece` can be moved by clicking on a different `Position` (if the two `Positions` are connected!):  
  * If the new `Position` is empty, then the `PlayerPiece` simply moves.  
  * If the new `Position` is occupied, the `PlayerPieces` engage in combat instead.  

 --- 

### Combat  
- Combat is initiated when one `PlayerPiece` (the **attacker**) is trying to move into another `PlayerPiece`'s Position (the **defender**).  
- Combat is a single round where both pieces pick one of their available abilities at random and resolve them simultaneously.  
- As a result both, one, or neither of the pieces may die.  
- If the attacker survives and the defender dies, then the attacker moves into the defender's position.  

 #### **HOWEVER!**  
- Movement, and therefore Combat, can only occur between connected `Positions`.
- Connections are created by the user by entering *magenta mode*.
  
---  

### Magenta Mode

- *Magenta mode* is an extension of the Focus system.
- Enter *magenta mode* by right-clicking on the currently-focused object  - That object becomes the **source**.
- Then, left-click around on other objects and they will become focused like the normal Focus system - Those are potential **targets**. 
- Right-click on the focused target to lock in the interaction.


| Source      |  Target       |   Interaction Result       |  
|-------------|---------------|----------------------------| 
| Position    |  Position     |  Create a 1-way connection |  
| Position    |  PlayerPiece  |  *Not yet implemented*     | 
| PlayerPiece |  Position     |  *Not yet implemented*     |  
| PlayerPiece |  PlayerPiece  |  *Not yet implemented*     |

- Creating two 1-way connections in opposite directions will upgrade the connection to a 2-way connection.
- 1-way connections are cyan, and 2-way connections are red.

---
Enjoy!  
-- Alex
