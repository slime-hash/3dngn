using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(ChunkTileData))]
public class ChunkTileDataDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        SerializedProperty positionProperty = property.FindPropertyRelative("position");
        SerializedProperty typeProperty = property.FindPropertyRelative("type");
        SerializedProperty rotateProperty = property.FindPropertyRelative("rotateY90");

        Rect contentRect = EditorGUI.PrefixLabel(position, label);
        int previousIndent = EditorGUI.indentLevel;
        EditorGUI.indentLevel = 0;

        float lineHeight = EditorGUIUtility.singleLineHeight;
        Rect cellRect = new Rect(contentRect.x, contentRect.y, contentRect.width * 0.36f, lineHeight);
        Rect typeRect = new Rect(cellRect.xMax + 6f, contentRect.y, contentRect.width * 0.34f, lineHeight);
        Rect rotateRect = new Rect(typeRect.xMax + 6f, contentRect.y, contentRect.xMax - typeRect.xMax - 6f, lineHeight);

        EditorGUI.PropertyField(cellRect, positionProperty, GUIContent.none);
        EditorGUI.PropertyField(typeRect, typeProperty, GUIContent.none);

        if (typeProperty.enumValueIndex == (int)TileType.Wood)
        {
            rotateProperty.boolValue = EditorGUI.ToggleLeft(rotateRect, "Rotate 90", rotateProperty.boolValue);
        }
        else
        {
            rotateProperty.boolValue = false;
            if (rotateRect.width > 0f)
                EditorGUI.LabelField(rotateRect, GUIContent.none);
        }

        EditorGUI.indentLevel = previousIndent;
        EditorGUI.EndProperty();
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUIUtility.singleLineHeight;
    }
}
