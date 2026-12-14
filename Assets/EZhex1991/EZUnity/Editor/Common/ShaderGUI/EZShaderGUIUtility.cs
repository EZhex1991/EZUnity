/* Author:          ezhex1991@outlook.com
 * CreateTime:      2019-02-25 20:16:03
 * Organization:    #ORGANIZATION#
 * Description:     
 */
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace EZhex1991.EZUnity
{
    public enum MaterialPropertyFilter
    {
        All,
        Exposed,
        Extra,
    }

    public static class EZShaderGUIUtility
    {
        private static GUIStyle m_BoldFoldout;
        private static GUIStyle boldFoldout
        {
            get
            {
                if (m_BoldFoldout == null) m_BoldFoldout = new GUIStyle(EditorStyles.foldout) { fontStyle = FontStyle.Bold };
                return m_BoldFoldout;
            }
        }

        public static void ShaderProperty(this MaterialEditor materialEditor, MaterialProperty property)
        {
            materialEditor.ShaderProperty(property, property.displayName);
        }
        public static void ShaderProperty(this MaterialEditor materialEditor, MaterialProperty property1, MaterialProperty property2)
        {
            Rect rect = EditorGUILayout.GetControlRect(true);

            EditorGUI.PrefixLabel(rect, new GUIContent(property1.displayName));
            materialEditor.ShaderProperty(MaterialEditor.GetLeftAlignedFieldRect(rect), property1, GUIContent.none);

            int oldIndentLevel = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            materialEditor.ShaderProperty(MaterialEditor.GetFlexibleRectBetweenFieldAndRightEdge(rect), property2, GUIContent.none);
            EditorGUI.indentLevel = oldIndentLevel;
        }

        public static void TextureProperty(this MaterialEditor materialEditor, MaterialProperty property)
        {
            materialEditor.TextureProperty(property, property.displayName);
        }
        public static void TexturePropertySingleLine(this MaterialEditor materialEditor, MaterialProperty property)
        {
            materialEditor.TexturePropertySingleLine(new GUIContent(property.displayName), property);
        }
        public static void TexturePropertySingleLine(this MaterialEditor materialEditor, MaterialProperty property, MaterialProperty extraProperty1)
        {
            materialEditor.TexturePropertySingleLine(new GUIContent(property.displayName), property, extraProperty1);
        }
        public static void TexturePropertySingleLine(this MaterialEditor materialEditor, MaterialProperty property, MaterialProperty extraProperty1, MaterialProperty extraProperty2)
        {
            materialEditor.TexturePropertySingleLine(new GUIContent(property.displayName), property, extraProperty1, extraProperty2);
        }
        public static void TexturePropertyTwoLines(this MaterialEditor materialEditor, MaterialProperty property, MaterialProperty extraProperty1, MaterialProperty extraProperty2)
        {
            materialEditor.TexturePropertyTwoLines(new GUIContent(property.displayName), property, extraProperty1, new GUIContent(extraProperty2.displayName), extraProperty2);
        }

        public static void TexturePropertyFeatured(this MaterialEditor materialEditor, MaterialProperty texture, string keyword, bool setupRequired = false)
        {
            EditorGUI.BeginChangeCheck();
            materialEditor.TexturePropertySingleLine(texture);
            if (EditorGUI.EndChangeCheck() || setupRequired)
            {
                if (!texture.hasMixedValue)
                {
                    foreach (Material mat in materialEditor.targets)
                    {
                        mat.SetKeyword(keyword, texture.textureValue != null);
                    }
                }
            }
        }
        public static void TexturePropertyFeatured(this MaterialEditor materialEditor, MaterialProperty texture, MaterialProperty extraProperty1, string keyword, bool setupRequired = false)
        {
            EditorGUI.BeginChangeCheck();
            materialEditor.TexturePropertySingleLine(texture, extraProperty1);
            if (EditorGUI.EndChangeCheck() || setupRequired)
            {
                if (!texture.hasMixedValue)
                {
                    foreach (Material mat in materialEditor.targets)
                    {
                        mat.SetKeyword(keyword, texture.textureValue != null);
                    }
                }
            }
        }
        public static void TexturePropertyFeatured(this MaterialEditor materialEditor, MaterialProperty texture, MaterialProperty extraProperty1, MaterialProperty extraProperty2, string keyword, bool setupRequired = false)
        {
            EditorGUI.BeginChangeCheck();
            materialEditor.TexturePropertySingleLine(texture, extraProperty1, extraProperty2);
            if (EditorGUI.EndChangeCheck() || setupRequired)
            {
                if (!texture.hasMixedValue)
                {
                    foreach (Material mat in materialEditor.targets)
                    {
                        mat.SetKeyword(keyword, texture.textureValue != null);
                    }
                }
            }
        }

        public static void KeywordsGUI(this MaterialEditor materialEditor)
        {
            if (materialEditor.targets.Length != 1) return;
            KeywordsGUI(materialEditor.serializedObject);
        }
        public static void ExtraPropertiesGUI(this MaterialEditor materialEditor)
        {
            if (materialEditor.targets.Length != 1)
            {
                if (GUILayout.Button("Optimize Properties"))
                {
                    for (int i = 0; i < materialEditor.targets.Length; i++)
                    {
                        Material material = materialEditor.targets[i] as Material;
                        SerializedObject serializedObject = new SerializedObject(material);
                        SerializedProperty m_SavedProperties = serializedObject.FindProperty("m_SavedProperties");
                        SerializedProperty m_TexEnvs = m_SavedProperties.FindPropertyRelative("m_TexEnvs");
                        SerializedProperty m_Floats = m_SavedProperties.FindPropertyRelative("m_Floats");
                        SerializedProperty m_Colors = m_SavedProperties.FindPropertyRelative("m_Colors");
                        OptimizeProperties(material, m_TexEnvs, m_Floats, m_Colors);
                        serializedObject.ApplyModifiedProperties();
                    }
                }
            }
            else
            {
                Material material = materialEditor.target as Material;
                SerializedObject serializedObject = materialEditor.serializedObject;
                SerializedProperty m_SavedProperties = serializedObject.FindProperty("m_SavedProperties");
                SerializedProperty m_TexEnvs = m_SavedProperties.FindPropertyRelative("m_TexEnvs");
                SerializedProperty m_Floats = m_SavedProperties.FindPropertyRelative("m_Floats");
                SerializedProperty m_Colors = m_SavedProperties.FindPropertyRelative("m_Colors");

                TexturePropertiesGUI(material, m_TexEnvs, MaterialPropertyFilter.Extra);
                PropertiesGUI(material, m_Floats, MaterialPropertyFilter.Extra);
                PropertiesGUI(material, m_Colors, MaterialPropertyFilter.Extra);

                serializedObject.ApplyModifiedProperties();
            }
        }

        // Expanded state per material and keyword group
        private static readonly HashSet<string> expandedKeywordGroups = new HashSet<string>();
        private const int DeleteAllKeywords = -2;

        // Materials serialize the keywords declared by the current shader in "m_ValidKeywords" and the others in "m_InvalidKeywords".
        public static void KeywordsGUI(SerializedObject serializedMaterial)
        {
            Material material = serializedMaterial.targetObject as Material;
            if (material == null) return;

            // material.shaderKeywords also returns invalid keywords, so valid keywords are read from enabledKeywords
            LocalKeyword[] validKeywords = material.enabledKeywords;
            string[] validNames = new string[validKeywords.Length];
            for (int i = 0; i < validNames.Length; i++)
            {
                validNames[i] = validKeywords[i].name;
            }
            int validIndex = KeywordGroupGUI(material, "Valid Keywords", validNames, false);
            if (validIndex >= 0)
            {
                Undo.RecordObject(material, "Delete Shader Keyword");
                material.DisableKeyword(validKeywords[validIndex]);
                EditorUtility.SetDirty(material);
                serializedMaterial.Update();
            }

            // Unity has no API to remove a single invalid keyword, so it is removed from the serialized array
            SerializedProperty invalidKeywords = serializedMaterial.FindProperty("m_InvalidKeywords");
            string[] invalidNames = new string[invalidKeywords.arraySize];
            for (int i = 0; i < invalidNames.Length; i++)
            {
                invalidNames[i] = invalidKeywords.GetArrayElementAtIndex(i).stringValue;
            }
            int invalidIndex = KeywordGroupGUI(material, "Invalid Keywords", invalidNames, true);
            if (invalidIndex == DeleteAllKeywords) invalidKeywords.ClearArray();
            else if (invalidIndex >= 0) invalidKeywords.DeleteArrayElementAtIndex(invalidIndex);
            if (invalidIndex != -1) serializedMaterial.ApplyModifiedProperties();
        }

        // Returns the index of the keyword to delete, DeleteAllKeywords, or -1.
        private static int KeywordGroupGUI(Material material, string label, string[] keywords, bool showDeleteAll)
        {
            string key = material.GetInstanceID() + "/" + label;
            bool expanded = expandedKeywordGroups.Contains(key);
            bool newExpanded = EditorGUILayout.Foldout(expanded, string.Format("{0} ({1})", label, keywords.Length), true, boldFoldout);
            if (newExpanded != expanded)
            {
                if (newExpanded) expandedKeywordGroups.Add(key);
                else expandedKeywordGroups.Remove(key);
            }
            if (!newExpanded) return -1;

            int result = -1;
            EditorGUI.indentLevel++;
            if (showDeleteAll && keywords.Length > 0)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(EditorGUI.indentLevel * 15);
                if (GUILayout.Button("Delete All")) result = DeleteAllKeywords;
                EditorGUILayout.EndHorizontal();
            }
            for (int i = 0; i < keywords.Length; i++)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.SelectableLabel(keywords[i], GUILayout.Height(EditorGUIUtility.singleLineHeight));
                if (GUILayout.Button("Delete", GUILayout.Width(80)))
                {
                    result = i;
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUI.indentLevel--;
            return result;
        }

        private static bool FilterProperty(bool hasProperty, MaterialPropertyFilter filter)
        {
            if (filter == MaterialPropertyFilter.All) return true;
            else if (filter == MaterialPropertyFilter.Exposed) return hasProperty;
            else if (filter == MaterialPropertyFilter.Extra) return !hasProperty;
            return true;
        }
        public static void PropertiesGUI(Material material, SerializedProperty m_TexEnvs, SerializedProperty m_Floats, SerializedProperty m_Colors, MaterialPropertyFilter filter)
        {
            TexturePropertiesGUI(material, m_TexEnvs, filter);
            PropertiesGUI(material, m_Floats, filter);
            PropertiesGUI(material, m_Colors, filter);
        }
        // Draws "<Filter> <Group> (count)" with an Optimize button and returns whether the group is expanded.
        private static bool PropertyGroupHeaderGUI(Material material, SerializedProperty property, MaterialPropertyFilter filter)
        {
            int count = 0;
            for (int i = 0; i < property.arraySize; i++)
            {
                string propertyName = property.GetArrayElementAtIndex(i).FindPropertyRelative("first").stringValue;
                if (FilterProperty(material.HasProperty(propertyName), filter)) count++;
            }

            EditorGUILayout.BeginHorizontal();
            property.isExpanded = EditorGUILayout.Foldout(property.isExpanded, string.Format("{0} {1} ({2})", filter, property.displayName, count), true, boldFoldout);
            if (GUILayout.Button("Optimize"))
            {
                OptimizeProperties(material, property);
            }
            EditorGUILayout.EndHorizontal();
            return property.isExpanded;
        }
        private const float DeleteButtonWidth = 80;
        // Reserves room for the Delete button on the right of a row and returns the button rect.
        private static Rect SplitDeleteButtonRect(ref Rect rect)
        {
            Rect buttonRect = new Rect(rect.xMax - DeleteButtonWidth, rect.y, DeleteButtonWidth, EditorGUIUtility.singleLineHeight);
            rect.xMax -= DeleteButtonWidth + EZEditorGUIUtility.marginHorizontal;
            return buttonRect;
        }
        // Deletes the property when clicked; only properties the shader does not declare can be deleted.
        private static bool DeleteButton(Rect rect, Material material, SerializedProperty property, int index, bool hasProperty)
        {
            using (new EditorGUI.DisabledScope(hasProperty))
            {
                if (!GUI.Button(rect, "Delete")) return false;
            }
            string propertyName = property.GetArrayElementAtIndex(index).FindPropertyRelative("first").stringValue;
            Debug.LogFormat(material, "Remove Property: {0} from {1}", propertyName, material.name);
            property.DeleteArrayElementAtIndex(index);
            return true;
        }
        private static void PropertiesGUI(Material material, SerializedProperty property, MaterialPropertyFilter filter)
        {
            if (PropertyGroupHeaderGUI(material, property, filter))
            {
                EditorGUI.indentLevel++;
                for (int i = property.arraySize - 1; i >= 0; i--)
                {
                    SerializedProperty child = property.GetArrayElementAtIndex(i);
                    SerializedProperty propertyName = child.FindPropertyRelative("first");

                    bool hasProperty = material.HasProperty(propertyName.stringValue);
                    if (FilterProperty(hasProperty, filter))
                    {
                        SerializedProperty propertyValue = child.FindPropertyRelative("second");
                        GUIContent label = new GUIContent(propertyName.stringValue);
                        Rect rect = EditorGUILayout.GetControlRect(true, EditorGUI.GetPropertyHeight(propertyValue, label, false));
                        Rect buttonRect = SplitDeleteButtonRect(ref rect);
                        EditorGUI.PropertyField(rect, propertyValue, label);
                        DeleteButton(buttonRect, material, property, i, hasProperty);
                    }
                }
                EditorGUI.indentLevel--;
            }
        }
        private static void TexturePropertiesGUI(Material material, SerializedProperty property, MaterialPropertyFilter filter)
        {
            float labelWidth = EditorGUIUtility.labelWidth;
            bool wideMode = EditorGUIUtility.wideMode;
            if (PropertyGroupHeaderGUI(material, property, filter))
            {
                EditorGUI.indentLevel++;
                for (int i = property.arraySize - 1; i >= 0; i--)
                {
                    SerializedProperty child = property.GetArrayElementAtIndex(i);
                    SerializedProperty propertyName = child.FindPropertyRelative("first");

                    bool hasProperty = material.HasProperty(propertyName.stringValue);
                    if (FilterProperty(hasProperty, filter))
                    {
                        SerializedProperty texEnv = child.FindPropertyRelative("second");
                        SerializedProperty texture = texEnv.FindPropertyRelative("m_Texture");
                        SerializedProperty scale = texEnv.FindPropertyRelative("m_Scale");
                        SerializedProperty offset = texEnv.FindPropertyRelative("m_Offset");

                        Rect rect = EditorGUILayout.GetControlRect(true);
                        Rect buttonRect = SplitDeleteButtonRect(ref rect);
                        texEnv.isExpanded = EZEditorGUIUtility.FoldoutPropertyField(rect, texEnv.isExpanded, texture, new GUIContent(propertyName.stringValue));
                        if (DeleteButton(buttonRect, material, property, i, hasProperty)) continue;

                        if (texEnv.isExpanded)
                        {
                            EditorGUIUtility.wideMode = true;
                            EditorGUI.indentLevel++;
                            EditorGUILayout.PropertyField(scale);
                            EditorGUILayout.PropertyField(offset);
                            EditorGUI.indentLevel--;
                        }
                    }
                }
                EditorGUI.indentLevel--;
                EditorGUIUtility.labelWidth = labelWidth;
                EditorGUIUtility.wideMode = wideMode;
            }
        }

        public static void OptimizeProperties(Material material, SerializedProperty m_TexEnvs, SerializedProperty m_Floats, SerializedProperty m_Colors)
        {
            OptimizeProperties(material, m_TexEnvs);
            OptimizeProperties(material, m_Floats);
            OptimizeProperties(material, m_Colors);
        }
        private static void OptimizeProperties(Material material, SerializedProperty property)
        {
            for (int j = property.arraySize - 1; j >= 0; j--)
            {
                SerializedProperty propertyName = property.GetArrayElementAtIndex(j).FindPropertyRelative("first");
                if (!material.HasProperty(propertyName.stringValue))
                {
                    Debug.LogFormat(material, "Remove Property: {0} from {1}", propertyName.stringValue, material.name);
                    property.DeleteArrayElementAtIndex(j);
                }
            }
        }
    }
}
