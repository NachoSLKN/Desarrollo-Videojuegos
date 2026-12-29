extends Node3D

@onready var move_state_machine = $AnimationTree.get("parameters/MoveStateMachine/playback")
@onready var attack_state_machine = $AnimationTree.get("parameters/AttackStateMachine/playback")
@onready var extra_animation = $AnimationTree.get_tree_root().get_node("ExtraAnimation")
@onready var face_material: StandardMaterial3D = $Rig/Skeleton3D/Godette_Head.get_surface_override_material(0)

var squash_and_stretch := 1.0:
	set(value):
		squash_and_stretch = value
		var negative = 1.0 + (1.0 - squash_and_stretch)
		scale = Vector3(negative, squash_and_stretch, negative)

var attacking := false

const faces = {
	"default": Vector3.ZERO,
	"blink": Vector3(0, 0.5, 0)
}

var rng = RandomNumberGenerator.new()

func _ready() -> void:
	for clip in ["Running_C", "Idle", "Jump_Idle"]:
		$AnimationPlayer.get_animation(clip).loop_mode = Animation.LOOP_LINEAR


func set_move_state(state_name: String) -> void:
	move_state_machine.travel(state_name)


func attack_toggle(value: bool):
	attacking = value


var melee_active := false
var first_strike := false

func attack() -> void:
	if attacking:
		return
	first_strike = $SecondAttackTimer.is_stopped()
	$SecondAttackTimer.stop()
	attacking = true
	attack_state_machine.start("Chop" if first_strike else "Slice", true)
	$AnimationTree.set("parameters/AttackOneShot/request", AnimationNodeOneShot.ONE_SHOT_REQUEST_FIRE)


func _process(_delta: float) -> void:
	var active: bool = $AnimationTree.get("parameters/AttackOneShot/active")
	var length: float = attack_state_machine.get_current_length()
	if melee_active and active and length > 0 and attack_state_machine.get_current_play_position() >= length - 0.01:
		$AnimationTree.set("parameters/AttackOneShot/request", AnimationNodeOneShot.ONE_SHOT_REQUEST_ABORT)
		active = false
	if melee_active and not active:
		attacking = false
		if first_strike:
			$SecondAttackTimer.start()
	melee_active = active


func defend(forward: bool) -> void:
	var tween = create_tween()
	tween.tween_method(_defend_change, 1.0 - float(forward), float(forward), 0.25)


func _defend_change(value: float) -> void:
	$AnimationTree.set("parameters/ShieldBlend/blend_amount", value)


func switch_weapon(weapon_active: bool) -> void:
	if weapon_active:
		$Rig/Skeleton3D/RightHandSlot/sword_1handed2.show()
		$Rig/Skeleton3D/RightHandSlot/wand2/wand.hide()
	else:
		$Rig/Skeleton3D/RightHandSlot/sword_1handed2.hide()
		$Rig/Skeleton3D/RightHandSlot/wand2/wand.show()


func cast_spell() -> void:
	if not attacking:
		extra_animation.animation = "Spellcast_Shoot"
		$AnimationTree.set("parameters/ExtraOneShot/request", AnimationNodeOneShot.ONE_SHOT_REQUEST_FIRE)


func hit() -> void:
	first_strike = false
	$SecondAttackTimer.stop()
	# Change the extra animation to Hit_A
	extra_animation.animation = "Hit_A"
	$AnimationTree.set("parameters/ExtraOneShot/request", AnimationNodeOneShot.ONE_SHOT_REQUEST_FIRE)
	$AnimationTree.set("parameters/AttackOneShot/request", AnimationNodeOneShot.ONE_SHOT_REQUEST_ABORT)
	attacking = false


func change_face(expression):
	face_material.uv1_offset = faces[expression]


func _on_blink_timer_timeout() -> void:
	change_face("blink")
	await get_tree().create_timer(0.2).timeout 
	change_face('default')
	$BlinkTimer.wait_time = rng.randf_range(1.5, 3.0)
