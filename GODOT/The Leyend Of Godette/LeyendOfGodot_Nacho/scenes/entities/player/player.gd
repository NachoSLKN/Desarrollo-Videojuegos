extends CharacterBody3D

@export var base_speed := 4.0
@onready var skin = $GodetteSkin
var sword := true
var mouse_released := false
var state := ""

func _ready() -> void:
    Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
    skin.switch_weapon(sword)

func _physics_process(delta: float) -> void:
    if Input.is_action_just_pressed("ui_cancel"):
        mouse_released = true
        Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    elif Input.is_action_just_pressed("ability"):
        if mouse_released:
            mouse_released = false
            Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
        elif not skin.attacking and not Input.is_action_pressed("block"):
            if sword:
                skin.attack()
            else:
                skin.cast_spell()
    if Input.is_action_just_pressed("switch weapon") and not skin.attacking:
        sword = not sword
        skin.switch_weapon(sword)
    if Input.is_action_just_pressed("block") or Input.is_action_just_released("block"):
        skin.defend(Input.is_action_pressed("block"))
    var direction := Input.get_vector("left", "right", "forward", "backward").rotated(-$CameraController.rotation.y)
    var speed := base_speed * (1.7 if Input.is_action_pressed("run") else 1.0)
    velocity.x = direction.x * speed
    velocity.z = direction.y * speed
    if direction.length_squared() > 0.001:
        skin.rotation.y = rotate_toward(skin.rotation.y, atan2(direction.x, direction.y), delta * 14.0)
    if not is_on_floor():
        velocity += get_gravity() * delta
    elif Input.is_action_just_pressed("jump"):
        velocity.y = 6.0
    move_and_slide()
    var next := "Jump" if not is_on_floor() else ("Running" if direction else "Idle")
    if state != next:
        state = next
        skin.set_move_state(state)
    RenderingServer.global_shader_parameter_set("player_position", global_position)
