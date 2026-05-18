using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(MovingPlatformChunkData.PathCellData))]
public class MovingPlatformPathCellDataDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        SerializedProperty positionProperty = property.FindPropertyRelative("position");
        SerializedProperty moveSpeedProperty = property.FindPropertyRelative("moveSpeed");
        SerializedProperty pauseAfterProperty = property.FindPropertyRelative("pauseAfter");
        SerializedProperty pauseDurationProperty = property.FindPropertyRelative("pauseDuration");

        Rect contentRect = EditorGUI.PrefixLabel(position, label);
        int previousIndent = EditorGUI.indentLevel;
        EditorGUI.indentLevel = 0;

        float lineHeight = EditorGUIUtility.singleLineHeight;
        float positionWidth = contentRect.width * 0.48f;
        float speedWidth = contentRect.width * 0.18f;
        float toggleWidth = contentRect.width - positionWidth - speedWidth - 8f;

        Rect positionRect = new Rect(contentRect.x, contentRect.y, positionWidth, lineHeight);
        Rect speedRect = new Rect(positionRect.xMax + 4f, contentRect.y, speedWidth, lineHeight);
        Rect toggleRect = new Rect(speedRect.xMax + 4f, contentRect.y, toggleWidth, lineHeight);

        EditorGUI.PropertyField(positionRect, positionProperty, GUIContent.none);
        EditorGUI.PropertyField(speedRect, moveSpeedProperty, GUIContent.none);
        pauseAfterProperty.boolValue = EditorGUI.ToggleLeft(toggleRect, "Pause After", pauseAfterProperty.boolValue);

        if (pauseAfterProperty.boolValue)
        {
            Rect pauseRect = new Rect(contentRect.x, contentRect.y + lineHeight + 2f, contentRect.width, lineHeight);
            EditorGUI.PropertyField(pauseRect, pauseDurationProperty);
        }
        else
        {
            pauseDurationProperty.floatValue = Mathf.Max(0f, pauseDurationProperty.floatValue);
        }

        EditorGUI.indentLevel = previousIndent;
        EditorGUI.EndProperty();
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        SerializedProperty pauseAfterProperty = property.FindPropertyRelative("pauseAfter");
        return pauseAfterProperty.boolValue
            ? (EditorGUIUtility.singleLineHeight * 2f) + 2f
            : EditorGUIUtility.singleLineHeight;
    }
}
