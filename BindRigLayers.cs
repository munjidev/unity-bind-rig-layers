using UnityEngine;
using UnityEngine.Animations.Rigging;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

[ExecuteAlways]
public class BindRigLayers : MonoBehaviour
{
	[SerializeField] private float bindDelay = 1.5f;

	private void OnEnable()
	{
		StartCoroutine(BindRigs());
	}

	private IEnumerator BindRigs()
	{
		yield return new WaitForSeconds(bindDelay);

		RigBuilder rigBuilder = GetComponent<RigBuilder>();

		if (rigBuilder == null)
		{
			yield break;
		}
		Animator cachedAnimator = GetComponent<Animator>();

		if (cachedAnimator == null)
		{
			yield break;
		}
		List<Rig> rigs = new List<Rig>();

		transform.GetComponentsInChildren(true, rigs);

		//Debug.Log($"Found {rigs.Count} rigs.");

		if (rigs.Count == 0)
		{
			Debug.LogWarning("No rigs found in hierarchy.");
			yield break;
		}
		List<RigLayer> rigLayers = rigBuilder.layers;

		// if any of the rig layers contains a found rig, do not add it, else add the found rig. slightly modified from https://bugnet.io/blog/fix-unity-animation-rigging-constraint-not-working to handle multiple rig constraints
		Transform rigRootBone = GetComponent<CharacterData>().rootBone;

		if (rigRootBone == null)
		{
			Debug.Log("CharacterData root bone ref is null.");
			yield break;
		}

		foreach (Rig rig in rigs)
		{
			bool alreadyBound = rigLayers.Exists(layer => layer.rig == rig);

			if (!alreadyBound)
			{
				rigLayers.Add(new RigLayer(rig, true));
			}

			RebindRigConstraints(rig, rigRootBone);
		}
		rigBuilder.layers = rigLayers;
		rigBuilder.Build();

#if UNITY_EDITOR
		if (!Application.isPlaying)
		{
			UnityEditor.EditorUtility.SetDirty(rigBuilder);
		}
#endif
	}

	// fetch all IRigCosntraint components in the character
	private void RebindRigConstraints(Rig rig, Transform rigRootBone)
	{
		MonoBehaviour[] allBehaviours = rig.GetComponentsInChildren<MonoBehaviour>(true);

		foreach (MonoBehaviour behaviour in allBehaviours)
		{
			if (behaviour == null || behaviour is not IRigConstraint constraint) // should handle all constraint types (tested with TwoBone and OverrideTransform as of this writing, not sure about the rest tho)
			{
				continue;
			}
			RebindSingleConstraint(behaviour, constraint, rigRootBone);
		}
	}

	private void RebindSingleConstraint(MonoBehaviour behaviour, IRigConstraint constraint, Transform rigRootBone)
	{
		// since the animation rigging's IRigConstraint data property only has a getter (https://github.com/needle-mirror/com.unity.animation.rigging/blob/master/Runtime/AnimationRig/IRigConstraint.cs), it should be modifiable by accessing the private backing field via reflection instead (https://stackoverflow.com/a/63652869)
		FieldInfo dataField = behaviour.GetType().GetField("m_Data", BindingFlags.NonPublic | BindingFlags.Instance);

		if (dataField == null)
		{
			return;
		}
		object dataBoxed = dataField.GetValue(behaviour);

		if (dataBoxed == null)
		{
			return;
		}
		var dataType = dataBoxed.GetType();
		bool changed = false;

		// try binding missing transform fields with required bones or constraint source objects
		foreach (var field in dataType.GetFields(BindingFlags.Public | BindingFlags.Instance))
		{
			if (field.FieldType != typeof(Transform))
			{
				continue;
			}
			Transform placeholder = field.GetValue(dataBoxed) as Transform;

			if (placeholder == null)
			{
				Debug.LogWarning($"Field '{field.Name}' was null.");
				continue;
			}
			Transform match = rigRootBone.FindChildByName(placeholder.name);

			if (match != null && match != placeholder)
			{
				field.SetValue(dataBoxed, match);
				changed = true;
			}
		}

		if (changed) // write to the IRigConstraint's data backing field
		{
			dataField.SetValue(behaviour, dataBoxed);

			#if UNITY_EDITOR
			UnityEditor.EditorUtility.SetDirty(behaviour);
			#endif
		}
	}
}
