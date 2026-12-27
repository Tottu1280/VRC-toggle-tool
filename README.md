<div align="center">
<img src="./images/logo.png"></img><br>
A powerful tool for making multiple toggles with only few clicks!
</div>

# Features
don't you ever feel annoyed when you have like...tons of shapekeys and have to set up multiple toggles for them? making gazillion animation clips, setting up paramators...its lowkey pain in the ass yknow?

Now I introduce you...**VRC Toggle tool**!

- Just select the menu you want to push toggles into, the mesh containing shape keys, choose the shape key you want to toggle, enter the “On” and “Off” values, and click the button—it’ll automatically handle everything from creating the animation to setting it up in the menu.
<img src="./images/AAAUGHHH.png"></img><br>
- Boolean / integer toggle: If you set multiple toggle into one group, it will submit as Int toggle!
    - The group name is used as the layer name in the Animation Controller.
<img src="./images/Grouping.png"></img><br>
- The registered name is used as-is in the Expression Menu.

## How to use
The tool is on Tools/VRC Toggle tool! Select your model to start set up!

## Warning
If you put something in any folder in "VRCToggleMaker_result" that will generated after you push the button, that file will wiped off when you hit the generate button again! **DO NOT PUT YOUR OWN FILE IN FOLDERS IN "VRCToggleMaker_result" FOLDER**.

## Can /Cannot do
| Feature                           |Detail                                                                                     |Status             |
|-----------                        |------                                                                                     |------             |
| Batch Making toggles              |Make Multiple Toggles at once(Make Animation clips,Make parametors and add control to menu)|:heavy_check_mark: |
| Bool Toggle                       |A classic toggle type...                                                                   |:heavy_check_mark: |
| Int Toggle                        |A toggle type that can handle with interger. Often used for expression                     |:heavy_check_mark: |
| Revert Previous Result            |When you did a mistake and redo Toggle generation wipe off the previous result             |:heavy_check_mark: |
| Generate extra menu               |When you made a group more than 8 it will make extra menu                                  |half yes (still have issue) |
| Shapekey Toggle                   |A toggle that will change a value of a shapekey                                            |:heavy_check_mark: |
| Toggle with Multiple Shapekeys    |A toggle that will change values of multiple shapekey                                      |:x:                |
| Save/Load                         |Save and load the toggle setting you set up                                                |:heavy_check_mark:                |
| GameObject Toggle                 |A toggle that will switch GameObject's visibility                                          |:x:                |
| Material Switch Toggle            |A toggle that will switch Material                                                         |:x:                |
| Toggle preset maker               |Make a button that will set multiple toggles to preset value                               |:x:                |

## Support this tool
if you liked this tool, please review my code since this is my first tool I made and release...I never got reviewed gulp but feel free to send a feedback
