using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(MovingPlatformChunkData))]
public class MovingPlatformChunkDataDrawer : PropertyDrawer
{
    private const float VerticalSpacing = 2f;

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        Rect foldoutRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, label, true);

        if (property.isExpanded)
        {
            SerializedProperty platformTypeProperty = property.FindPropertyRelative("platformType");
            SerializedProperty useWaveControllerProperty = property.FindPropertyRelative("useWaveController");
            SerializedProperty waveIdProperty = property.FindPropertyRelative("waveId");
            SerializedProperty useCustomWaveDelayProperty = property.FindPropertyRelative("useCustomWaveDelay");
            SerializedProperty waveDelayProperty = property.FindPropertyRelative("waveDelay");
            SerializedProperty tileCellsProperty = property.FindPropertyRelative("tileCells");
            SerializedProperty pathCellsProperty = property.FindPropertyRelative("pathCells");

            float y = foldoutRect.yMax + VerticalSpacing;
            int previousIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel++;

            y = DrawProperty(position, y, platformTypeProperty);

            bool isAutoLoop = (MovingPlatformType)platformTypeProperty.enumValueIndex == MovingPlatformType.AutoLoop;
            if (isAutoLoop)
            {
                useWaveControllerProperty.boolValue = EditorGUI.ToggleLeft(
                    new Rect(position.x, y, position.width, EditorGUIUtility.singleLineHeight),
                    "Use Wave Controller",
                    useWaveControllerProperty.boolValue);
                y += EditorGUIUtility.singleLineHeight + VerticalSpacing;

                if (useWaveControllerProperty.boolValue)
                {
                    y = DrawProperty(position, y, waveIdProperty);
                    useCustomWaveDelayProperty.boolValue = EditorGUI.ToggleLeft(
                        new Rect(position.x, y, position.width, EditorGUIUtility.singleLineHeight),
                        "Use Custom Wave Delay",
                        useCustomWaveDelayProperty.boolValue);
                    y += EditorGUIUtility.singleLineHeight + VerticalSpacing;

                    if (useCustomWaveDelayProperty.boolValue)
                    {
                        waveDelayProperty.floatValue = Mathf.Max(0f, waveDelayProperty.floatValue);
                        y = DrawProperty(position, y, waveDelayProperty);
                    }
                }
            }
            else
            {
                useWaveControllerProperty.boolValue = false;
                useCustomWaveDelayProperty.boolValue = false;
            }

            y = DrawProperty(position, y, tileCellsProperty, true);
            DrawProperty(position, y, pathCellsProperty, true);

            EditorGUI.indentLevel = previousIndent;
        }

        EditorGUI.EndProperty();
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float height = EditorGUIUtility.singleLineHeight;
        if (!property.isExpanded)
            return height;

        SerializedProperty platformTypeProperty = property.FindPropertyRelative("platformType");
        SerializedProperty useWaveControllerProperty = property.FindPropertyRelative("useWaveController");
        SerializedProperty useCustomWaveDelayProperty = property.FindPropertyRelative("useCustomWaveDelay");
        SerializedProperty tileCellsProperty = property.FindPropertyRelative("tileCells");
        SerializedProperty pathCellsProperty = property.FindPropertyRelative("pathCells");

        height += VerticalSpacing + EditorGUI.GetPropertyHeight(platformTypeProperty);

        bool isAutoLoop = (MovingPlatformType)platformTypeProperty.enumValueIndex == MovingPlatformType.AutoLoop;
        if (isAutoLoop)
        {
            height += VerticalSpacing + EditorGUIUtility.singleLineHeight;

            if (useWaveControllerProperty.boolValue)
            {
                SerializedProperty waveIdProperty = property.FindPropertyRelative("waveId");
                height += VerticalSpacing + EditorGUI.GetPropertyHeight(waveIdProperty);
                height += VerticalSpacing + EditorGUIUtility.singleLineHeight;

                if (useCustomWaveDelayProperty.boolValue)
                {
                    SerializedProperty waveDelayProperty = property.FindPropertyRelative("waveDelay");
                    height += VerticalSpacing + EditorGUI.GetPropertyHeight(waveDelayProperty);
                }
            }
        }

        height += VerticalSpacing + EditorGUI.GetPropertyHeight(tileCellsProperty, true);
        height += VerticalSpacing + EditorGUI.GetPropertyHeight(pathCellsProperty, true);

        return height;
    }

    private static float DrawProperty(Rect position, float y, SerializedProperty property, bool includeChildren = false)
    {
        float height = EditorGUI.GetPropertyHeight(property, includeChildren);
        EditorGUI.PropertyField(
            new Rect(position.x, y, position.width, height),
            property,
            includeChildren);
        return y + height + VerticalSpacing;
    }
}
