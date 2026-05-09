using UnityEditor;
using UnityEngine;

namespace QCore.Math.Editor
{
    /// <summary>
    /// Inspector drawer for <see cref="TycoonNumber"/>: shows a single
    /// text field that round-trips through <c>Parse</c> /
    /// <c>ToInvariantString</c>, plus a tiny preview of the resulting
    /// formatted value.
    /// </summary>
    [CustomPropertyDrawer(typeof(TycoonNumber))]
    public sealed class TycoonNumberPropertyDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            // Layout: [label][text field         ][preview]
            EditorGUI.BeginProperty(position, label, property);

            // Reconstruct the underlying TycoonNumber from its serialized
            // sub-fields. We assume the field names match the Unity
            // serialization hints in TycoonNumber.cs.
            var signProp  = property.FindPropertyRelative("_sign");
            var layerProp = property.FindPropertyRelative("_layer");
            var magProp   = property.FindPropertyRelative("_mag");

            var current = TycoonNumber.FromComponents(
                (sbyte)signProp.intValue,
                layerProp.intValue,
                magProp.doubleValue);

            // Editable string box.
            var labelRect   = new Rect(position.x, position.y, EditorGUIUtility.labelWidth, position.height);
            var fieldRect   = new Rect(position.x + EditorGUIUtility.labelWidth, position.y,
                                        position.width - EditorGUIUtility.labelWidth - 80, position.height);
            var previewRect = new Rect(fieldRect.xMax + 4, position.y, 76, position.height);

            EditorGUI.PrefixLabel(labelRect, label);
            string text = EditorGUI.DelayedTextField(fieldRect, current.ToInvariantString());

            if (text != current.ToInvariantString())
            {
                if (TycoonNumber.TryParse(text, out var parsed))
                {
                    signProp.intValue   = parsed.Sign;
                    layerProp.intValue  = parsed.Layer;
                    magProp.doubleValue = parsed.Mag;
                }
                else
                {
                    Debug.LogWarning($"TycoonNumber: cannot parse '{text}'.");
                }
            }

            // Read-only formatted preview using the active notation.
            EditorGUI.LabelField(previewRect,
                MixedScientificNotation.Instance.Format(current),
                EditorStyles.miniLabel);

            EditorGUI.EndProperty();
        }
    }
}
