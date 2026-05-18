using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(MovingPlatformChunkData.TileLocalCellData))]
public class MovingPlatformTileLocalCellDataDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        SerializedProperty cellProperty = property.FindPropertyRelative("position");
        SerializedProperty tileTypeProperty = property.FindPropertyRelative("tileType");
        SerializedProperty woodVariantProperty = property.FindPropertyRelative("woodVariant");
        SerializedProperty rotationProperty = property.FindPropertyRelative("rotation");
        bool isWood = tileTypeProperty.enumValueIndex == (int)TileType.Wood;

        Rect contentRect = EditorGUI.PrefixLabel(position, label);
        int previousIndent = EditorGUI.indentLevel;
        EditorGUI.indentLevel = 0;

        float lineHeight = EditorGUIUtility.singleLineHeight;
        if (isWood)
        {
            float cellWidth = contentRect.width * 0.26f;
            float typeWidth = contentRect.width * 0.23f;
            float variantWidth = contentRect.width * 0.23f;
            float rotationWidth = contentRect.width - cellWidth - typeWidth - variantWidth - 12f;

            Rect cellRect = new Rect(contentRect.x, contentRect.y, cellWidth, lineHeight);
            Rect typeRect = new Rect(cellRect.xMax + 4f, contentRect.y, typeWidth, lineHeight);
            Rect variantRect = new Rect(typeRect.xMax + 4f, contentRect.y, variantWidth, lineHeight);
            Rect rotationRect = new Rect(variantRect.xMax + 4f, contentRect.y, rotationWidth, lineHeight);

            EditorGUI.PropertyField(cellRect, cellProperty, GUIContent.none);
            EditorGUI.PropertyField(typeRect, tileTypeProperty, GUIContent.none);
            EditorGUI.PropertyField(variantRect, woodVariantProperty, GUIContent.none);
            EditorGUI.PropertyField(rotationRect, rotationProperty, GUIContent.none);
        }
        else
        {
            float cellWidth = contentRect.width * 0.35f;
            float typeWidth = contentRect.width * 0.31f;
            float rotationWidth = contentRect.width - cellWidth - typeWidth - 8f;
            Rect cellRect = new Rect(contentRect.x, contentRect.y, cellWidth, lineHeight);
            Rect typeRect = new Rect(cellRect.xMax + 4f, contentRect.y, typeWidth, lineHeight);
            Rect rotationRect = new Rect(typeRect.xMax + 4f, contentRect.y, rotationWidth, lineHeight);

            EditorGUI.PropertyField(cellRect, cellProperty, GUIContent.none);
            EditorGUI.PropertyField(typeRect, tileTypeProperty, GUIContent.none);
            woodVariantProperty.enumValueIndex = (int)WoodTileVariant.Variant1;
            EditorGUI.PropertyField(rotationRect, rotationProperty, GUIContent.none);
        }

        EditorGUI.indentLevel = previousIndent;
        EditorGUI.EndProperty();
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUIUtility.singleLineHeight;
    }
}
