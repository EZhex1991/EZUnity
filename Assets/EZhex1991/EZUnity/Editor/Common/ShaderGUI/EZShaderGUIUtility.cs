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

    // Foldout state of the material groups shared by several materials, for example in a window that lists many materials.
    [System.Serializable]
    public class MaterialGroupFoldouts
    {
        public bool texEnvs;
        public bool floats;
        public bool colors;
        public bool validKeywords;
        public bool invalidKeywords;

        public void SetAll(bool expanded)
        {
            texEnvs = floats = colors = validKeywords = invalidKeywords = expanded;
        }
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

            using (new EditorGUI.IndentLevelScope(-EditorGUI.indentLevel))
            {
                materialEditor.ShaderProperty(MaterialEditor.GetFlexibleRectBetweenFieldAndRightEdge(rect), property2, GUIContent.none);
            }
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
            using (EditorGUI.ChangeCheckScope check = new EditorGUI.ChangeCheckScope())
            {
                materialEditor.TexturePropertySingleLine(texture);
                if ((check.changed || setupRequired) && !texture.hasMixedValue)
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
            using (EditorGUI.ChangeCheckScope check = new EditorGUI.ChangeCheckScope())
            {
                materialEditor.TexturePropertySingleLine(texture, extraProperty1);
                if ((check.changed || setupRequired) && !texture.hasMixedValue)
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
            using (EditorGUI.ChangeCheckScope check = new EditorGUI.ChangeCheckScope())
            {
                materialEditor.TexturePropertySingleLine(texture, extraProperty1, extraProperty2);
                if ((check.changed || setupRequired) && !texture.hasMixedValue)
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

                PropertiesGUI(material, m_TexEnvs, m_Floats, m_Colors, MaterialPropertyFilter.Extra);

                serializedObject.ApplyModifiedProperties();
            }
        }

        // Expanded state per material and keyword group
        private static readonly HashSet<string> expandedKeywordGroups = new HashSet<string>();
        private const int DeleteAllKeywords = -2;

        // Materials serialize the keywords declared by the current shader in "m_ValidKeywords" and the others in "m_InvalidKeywords".
        // foldouts: shared group state; when null, each material keeps its own state
        public static void KeywordsGUI(SerializedObject serializedMaterial, MaterialGroupFoldouts foldouts = null)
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
            bool validExpanded = foldouts != null ? foldouts.validKeywords : IsKeywordGroupExpanded(material, "Valid Keywords");
            int validIndex = KeywordGroupGUI("Valid Keywords", validNames, false, ref validExpanded);
            if (foldouts != null) foldouts.validKeywords = validExpanded;
            else SetKeywordGroupExpanded(material, "Valid Keywords", validExpanded);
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
            bool invalidExpanded = foldouts != null ? foldouts.invalidKeywords : IsKeywordGroupExpanded(material, "Invalid Keywords");
            int invalidIndex = KeywordGroupGUI("Invalid Keywords", invalidNames, true, ref invalidExpanded);
            if (foldouts != null) foldouts.invalidKeywords = invalidExpanded;
            else SetKeywordGroupExpanded(material, "Invalid Keywords", invalidExpanded);
            if (invalidIndex == DeleteAllKeywords) invalidKeywords.ClearArray();
            else if (invalidIndex >= 0) invalidKeywords.DeleteArrayElementAtIndex(invalidIndex);
            if (invalidIndex != -1) serializedMaterial.ApplyModifiedProperties();
        }

        // Returns the index of the keyword to delete, DeleteAllKeywords, or -1.
        private static bool IsKeywordGroupExpanded(Material material, string label)
        {
            return expandedKeywordGroups.Contains(material.GetInstanceID() + "/" + label);
        }
        private static void SetKeywordGroupExpanded(Material material, string label, bool expanded)
        {
            string key = material.GetInstanceID() + "/" + label;
            if (expanded) expandedKeywordGroups.Add(key);
            else expandedKeywordGroups.Remove(key);
        }
        private static int KeywordGroupGUI(string label, string[] keywords, bool showDeleteAll, ref bool expanded)
        {
            expanded = EditorGUILayout.Foldout(expanded, string.Format("{0} ({1})", label, keywords.Length), true, boldFoldout);
            if (!expanded) return -1;

            int result = -1;
            using (new EditorGUI.IndentLevelScope())
            {
                if (showDeleteAll && keywords.Length > 0)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Space(EditorGUI.indentLevel * 15);
                        if (GUILayout.Button("Delete All")) result = DeleteAllKeywords;
                    }
                }
                for (int i = 0; i < keywords.Length; i++)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.SelectableLabel(keywords[i], GUILayout.Height(EditorGUIUtility.singleLineHeight));
                        if (GUILayout.Button("Delete", GUILayout.Width(80)))
                        {
                            result = i;
                        }
                    }
                }
            }
            return result;
        }

        private static bool FilterProperty(bool hasProperty, MaterialPropertyFilter filter)
        {
            if (filter == MaterialPropertyFilter.All) return true;
            else if (filter == MaterialPropertyFilter.Exposed) return hasProperty;
            else if (filter == MaterialPropertyFilter.Extra) return !hasProperty;
            return true;
        }
        // foldouts: shared group state; when null, each property array keeps its own isExpanded state
        public static void PropertiesGUI(Material material, SerializedProperty m_TexEnvs, SerializedProperty m_Floats, SerializedProperty m_Colors, MaterialPropertyFilter filter, MaterialGroupFoldouts foldouts = null)
        {
            if (foldouts == null)
            {
                m_TexEnvs.isExpanded = TexturePropertiesGUI(material, m_TexEnvs, filter, m_TexEnvs.isExpanded);
                m_Floats.isExpanded = PropertiesGUI(material, m_Floats, filter, m_Floats.isExpanded);
                m_Colors.isExpanded = PropertiesGUI(material, m_Colors, filter, m_Colors.isExpanded);
            }
            else
            {
                foldouts.texEnvs = TexturePropertiesGUI(material, m_TexEnvs, filter, foldouts.texEnvs);
                foldouts.floats = PropertiesGUI(material, m_Floats, filter, foldouts.floats);
                foldouts.colors = PropertiesGUI(material, m_Colors, filter, foldouts.colors);
            }
        }
        // Draws "<Filter> <Group> (count)" with an Optimize button and returns whether the group is expanded.
        private static bool PropertyGroupHeaderGUI(Material material, SerializedProperty property, MaterialPropertyFilter filter, bool expanded)
        {
            int count = 0;
            for (int i = 0; i < property.arraySize; i++)
            {
                string propertyName = property.GetArrayElementAtIndex(i).FindPropertyRelative("first").stringValue;
                if (FilterProperty(material.HasProperty(propertyName), filter)) count++;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                expanded = EditorGUILayout.Foldout(expanded, string.Format("{0} {1} ({2})", filter, property.displayName, count), true, boldFoldout);
                if (GUILayout.Button("Optimize"))
                {
                    OptimizeProperties(material, property);
                }
            }
            return expanded;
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
        private static bool PropertiesGUI(Material material, SerializedProperty property, MaterialPropertyFilter filter, bool expanded)
        {
            if (!PropertyGroupHeaderGUI(material, property, filter, expanded)) return false;
            using (new EditorGUI.IndentLevelScope())
            {
                for (int i = property.arraySize - 1; i >= 0; i--)
                {
                    SerializedProperty child = property.GetArrayElementAtIndex(i);
                    SerializedProperty propertyName = child.FindPropertyRelative("first");

                    bool hasProperty = material.HasProperty(propertyName.stringValue);
                    if (!FilterProperty(hasProperty, filter)) continue;

                    SerializedProperty propertyValue = child.FindPropertyRelative("second");
                    GUIContent label = new GUIContent(propertyName.stringValue);
                    Rect rect = EditorGUILayout.GetControlRect(true, EditorGUI.GetPropertyHeight(propertyValue, label, false));
                    Rect buttonRect = SplitDeleteButtonRect(ref rect);
                    EditorGUI.PropertyField(rect, propertyValue, label);
                    DeleteButton(buttonRect, material, property, i, hasProperty);
                }
            }
            return true;
        }
        private static bool TexturePropertiesGUI(Material material, SerializedProperty property, MaterialPropertyFilter filter, bool expanded)
        {
            if (!PropertyGroupHeaderGUI(material, property, filter, expanded)) return false;
            bool wideMode = EditorGUIUtility.wideMode;
            using (new EditorGUI.IndentLevelScope())
            {
                for (int i = property.arraySize - 1; i >= 0; i--)
                {
                    SerializedProperty child = property.GetArrayElementAtIndex(i);
                    SerializedProperty propertyName = child.FindPropertyRelative("first");

                    bool hasProperty = material.HasProperty(propertyName.stringValue);
                    if (!FilterProperty(hasProperty, filter)) continue;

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
                        using (new EditorGUI.IndentLevelScope())
                        {
                            EditorGUILayout.PropertyField(scale);
                            EditorGUILayout.PropertyField(offset);
                        }
                    }
                }
            }
            EditorGUIUtility.wideMode = wideMode;
            return true;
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
