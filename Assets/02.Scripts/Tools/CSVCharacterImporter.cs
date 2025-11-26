#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// CSV를 통해 CharacterDataSO를 생성하는 에디터 도구
/// </summary>
public class CSVCharacterImporter : EditorWindow
{
    private TextAsset characterCSV;
    private TextAsset skillCSV;
    private TextAsset passiveSkillCSV;
    
    private string outputPath = "Assets/Resources/Characters/";
    private string skillOutputPath = "Assets/Resources/Skills/";
    private string passiveSkillOutputPath = "Assets/Resources/Skills/Passive/";

    [MenuItem("Tools/CSV Character Importer")]
    public static void ShowWindow()
    {
        GetWindow<CSVCharacterImporter>("CSV Character Importer");
    }

    private void OnGUI()
    {
        GUILayout.Label("CSV Character Importer", EditorStyles.boldLabel);
        
        EditorGUILayout.Space();
        
        characterCSV = (TextAsset)EditorGUILayout.ObjectField("Character CSV", characterCSV, typeof(TextAsset), false);
        skillCSV = (TextAsset)EditorGUILayout.ObjectField("Skill CSV", skillCSV, typeof(TextAsset), false);
        passiveSkillCSV = (TextAsset)EditorGUILayout.ObjectField("Passive Skill CSV", passiveSkillCSV, typeof(TextAsset), false);
        
        EditorGUILayout.Space();
        
        outputPath = EditorGUILayout.TextField("Character Output Path", outputPath);
        skillOutputPath = EditorGUILayout.TextField("Skill Output Path", skillOutputPath);
        passiveSkillOutputPath = EditorGUILayout.TextField("Passive Skill Output Path", passiveSkillOutputPath);
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("Import Skills"))
        {
            if (skillCSV != null)
                ImportSkills();
            else
                Debug.LogError("Skill CSV가 없습니다!");
        }
        
        if (GUILayout.Button("Import Passive Skills"))
        {
            if (passiveSkillCSV != null)
                ImportPassiveSkills();
            else
                Debug.LogError("Passive Skill CSV가 없습니다!");
        }
        
        if (GUILayout.Button("Import Characters"))
        {
            if (characterCSV != null)
                ImportCharacters();
            else
                Debug.LogError("Character CSV가 없습니다!");
        }
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("Import All"))
        {
            if (skillCSV != null && passiveSkillCSV != null && characterCSV != null)
            {
                ImportSkills();
                ImportPassiveSkills();
                ImportCharacters();
            }
            else
            {
                Debug.LogError("모든 CSV 파일을 설정해주세요!");
            }
        }
    }

    private void ImportSkills()
    {
        if (!Directory.Exists(skillOutputPath))
            Directory.CreateDirectory(skillOutputPath);

        string[] lines = skillCSV.text.Split('\n');
        
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            
            string[] data = ParseCSVLine(lines[i]);
            if (data.Length < 5) continue;

            SkillDataSO skill = CreateInstance<SkillDataSO>();
            
            skill.skillID = data[0].Trim();
            skill.skillName = data[1].Trim();
            skill.description = data[2].Trim();
            skill.triggerType = ParseEnum<SkillTriggerType>(data[3]);
            skill.triggerChance = SafeParseFloat(data[4], 1f);
            
            if (data.Length > 5) skill.cooldown = SafeParseInt(data[5], 0);
            if (data.Length > 6) skill.targetType = ParseEnum<SkillTargetType>(data[6]);
            if (data.Length > 7) skill.maxTargets = SafeParseInt(data[7], 1);
            
            // 스킬 효과 파싱 (8번 인덱스부터)
            if (data.Length > 8)
            {
                skill.effects = ParseSkillEffects(data, 8);
            }

            string path = $"{skillOutputPath}{skill.skillID}.asset";
            AssetDatabase.CreateAsset(skill, path);
            Debug.Log($"스킬 생성: {skill.skillName} ({skill.effects.Count}개 효과)");
        }
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"스킬 임포트 완료! 총 {lines.Length - 1}개");
    }

    private void ImportPassiveSkills()
    {
        if (!Directory.Exists(passiveSkillOutputPath))
            Directory.CreateDirectory(passiveSkillOutputPath);

        string[] lines = passiveSkillCSV.text.Split('\n');
        
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            
            string[] data = ParseCSVLine(lines[i]);
            if (data.Length < 4) continue;

            PassiveSkillDataSO passive = CreateInstance<PassiveSkillDataSO>();
            
            passive.skillID = data[0].Trim();
            passive.skillName = data[1].Trim();
            passive.description = data[2].Trim();
            passive.triggerType = ParseEnum<PassiveTriggerType>(data[3]);
            
            // 패시브 효과 파싱 (4번 인덱스부터)
            if (data.Length > 4)
            {
                passive.effects = ParsePassiveEffects(data, 4);
            }

            string path = $"{passiveSkillOutputPath}{passive.skillID}.asset";
            AssetDatabase.CreateAsset(passive, path);
            Debug.Log($"패시브 스킬 생성: {passive.skillName} ({passive.effects.Count}개 효과)");
        }
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"패시브 스킬 임포트 완료! 총 {lines.Length - 1}개");
    }

    private void ImportCharacters()
    {
        if (!Directory.Exists(outputPath))
            Directory.CreateDirectory(outputPath);

        string[] lines = characterCSV.text.Split('\n');
        
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            
            string[] data = ParseCSVLine(lines[i]);
            if (data.Length < 9) continue;

            CharacterDataSO character = CreateInstance<CharacterDataSO>();
            
            character.characterID = data[0].Trim();
            character.characterName = data[1].Trim();
            character.characterType = ParseEnum<CharacterType>(data[2]);
            character.evolutionType = ParseEnum<EvolutionType>(data[3]);
            
            if (data.Length > 4) character.buyCost = SafeParseInt(data[4], 3);
            if (data.Length > 5) character.baseAttack = SafeParseInt(data[5], 10);
            if (data.Length > 6) character.baseHealth = SafeParseInt(data[6], 15);
            if (data.Length > 7) character.baseSpeed = SafeParseInt(data[7], 8);
            if (data.Length > 8) character.skillDescription = data[8].Trim();
            
            // 진화 조건 (9-12)
            if (data.Length > 9) character.evolutionRequirements.attackThreshold = SafeParseInt(data[9], 0);
            if (data.Length > 10) character.evolutionRequirements.healthThreshold = SafeParseInt(data[10], 0);
            if (data.Length > 11) character.evolutionRequirements.speedThreshold = SafeParseInt(data[11], 0);
            if (data.Length > 12) character.evolutionRequirements.requiredAttributeCount = SafeParseInt(data[12], 0);
            
            // 속성 (13)
            if (data.Length > 13 && !string.IsNullOrWhiteSpace(data[13]))
            {
                string[] elements = data[13].Split('|');
                foreach (var elem in elements)
                {
                    if (!string.IsNullOrWhiteSpace(elem))
                        character.elements.Add(ParseEnum<ElementType>(elem.Trim()));
                }
            }
            
            // 스킬 ID 목록 (14)
            if (data.Length > 14 && !string.IsNullOrWhiteSpace(data[14]))
            {
                string[] skillIDs = data[14].Split('|');
                foreach (var skillID in skillIDs)
                {
                    if (string.IsNullOrWhiteSpace(skillID)) continue;
                    var skill = LoadSkill(skillID.Trim());
                    if (skill != null)
                        character.skills.Add(skill);
                }
            }
            
            // 패시브 스킬 ID 목록 (15)
            if (data.Length > 15 && !string.IsNullOrWhiteSpace(data[15]))
            {
                string[] passiveIDs = data[15].Split('|');
                foreach (var passiveID in passiveIDs)
                {
                    if (string.IsNullOrWhiteSpace(passiveID)) continue;
                    var passive = LoadPassiveSkill(passiveID.Trim());
                    if (passive != null)
                        character.passiveSkills.Add(passive);
                }
            }

            string path = $"{outputPath}Character_{character.characterID}.asset";
            AssetDatabase.CreateAsset(character, path);
            Debug.Log($"캐릭터 생성: {path}");
        }
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("캐릭터 임포트 완료!");
    }

    private string[] ParseCSVLine(string line)
    {
        List<string> result = new List<string>();
        bool inQuotes = false;
        string current = "";
        
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            
            if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (c == ',' && !inQuotes)
            {
                result.Add(current);
                current = "";
            }
            else
            {
                current += c;
            }
        }
        
        result.Add(current);
        return result.ToArray();
    }

    private T ParseEnum<T>(string value) where T : System.Enum
    {
        try
        {
            return (T)System.Enum.Parse(typeof(T), value.Trim(), true);
        }
        catch
        {
            Debug.LogWarning($"Failed to parse enum {typeof(T).Name}: {value}");
            return default(T);
        }
    }

    private List<SkillEffect> ParseSkillEffects(string[] data, int startIndex)
    {
        List<SkillEffect> effects = new List<SkillEffect>();
        
        // 효과당 19개 필드 (grantElement까지)
        int fieldsPerEffect = 19;
        
        for (int i = startIndex; i < data.Length; i += fieldsPerEffect)
        {
            // 최소한 effectType 필드는 있어야 함
            if (i >= data.Length || string.IsNullOrWhiteSpace(data[i])) break;
            
            // 필요한 필드가 모두 있는지 확인
            if (i + fieldsPerEffect - 1 >= data.Length) break;
            
            SkillEffect effect = new SkillEffect();
            
            effect.effectType = ParseEnum<SkillEffectType>(data[i]);
            effect.damageCalcType = ParseEnum<DamageCalculationType>(data[i + 1]);
            effect.flatValue = SafeParseInt(data[i + 2], 0);
            effect.percentValue = SafeParseFloat(data[i + 3], 0f);
            effect.percentBasedOn = ParseEnum<StatType>(data[i + 4]);
            effect.buffType = ParseEnum<BuffType>(data[i + 5]);
            effect.buffDuration = SafeParseInt(data[i + 6], 0);
            effect.buffStack = SafeParseInt(data[i + 7], 1);
            effect.statType = ParseEnum<StatType>(data[i + 8]);
            effect.modifierType = ParseEnum<EStatModifier>(data[i + 9]);
            effect.statChangeValue = SafeParseFloat(data[i + 10], 0f);
            effect.isPermanent = ParseBool(data[i + 11]);
            effect.specialEffect = ParseEnum<SpecialEffectType>(data[i + 12]);
            effect.specialValue = SafeParseInt(data[i + 13], 0);
            effect.specialFloatValue = SafeParseFloat(data[i + 14], 0f);
            effect.affectAllAllies = ParseBool(data[i + 15]);
            effect.affectSelf = ParseBool(data[i + 16]);
            effect.targetPosition = SafeParseInt(data[i + 17], -1);
            effect.grantElement = ParseEnum<ElementType>(data[i + 18]);
            
            effects.Add(effect);
            
            if (showDetailedLogs)
            {
                Debug.Log($"     효과 파싱: {effect.effectType} (버프:{effect.buffType}, 특수:{effect.specialEffect})");
            }
        }
        
        return effects;
    }

    private List<PassiveEffect> ParsePassiveEffects(string[] data, int startIndex)
    {
        List<PassiveEffect> effects = new List<PassiveEffect>();
        
        // 효과당 16개 필드 (affectAllAllies까지)
        int fieldsPerEffect = 16;
        
        for (int i = startIndex; i < data.Length; i += fieldsPerEffect)
        {
            // 최소한 effectType 필드는 있어야 함
            if (i >= data.Length || string.IsNullOrWhiteSpace(data[i])) break;
            
            // 필요한 필드가 모두 있는지 확인
            if (i + fieldsPerEffect - 1 >= data.Length) break;
            
            PassiveEffect effect = new PassiveEffect();
            
            effect.effectType = ParseEnum<PassiveEffectType>(data[i]);
            effect.statType = ParseEnum<StatType>(data[i + 1]);
            effect.modifierType = ParseEnum<EStatModifier>(data[i + 2]);
            effect.boostValue = SafeParseFloat(data[i + 3], 0f);
            effect.requiresCondition = ParseBool(data[i + 4]);
            
            // 조건 파싱 (requiresCondition이 true일 때만)
            if (effect.requiresCondition)
            {
                effect.condition = new SkillCondition
                {
                    conditionType = ParseEnum<ConditionType>(data[i + 5]),
                    comparison = ParseEnum<ComparisonType>(data[i + 6]),
                    value = SafeParseInt(data[i + 7], 0),
                    requiredBuff = ParseEnum<BuffType>(data[i + 8]),
                    minAlliesAlive = SafeParseInt(data[i + 9], 0),
                    maxAlliesAlive = SafeParseInt(data[i + 10], 99)
                };
            }
            
            effect.specialEffect = ParseEnum<SpecialEffectType>(data[i + 11]);
            effect.specialValue = SafeParseFloat(data[i + 12], 0f);
            effect.grantElement = ParseEnum<ElementType>(data[i + 13]);
            effect.targetPosition = SafeParseInt(data[i + 14], -1);
            effect.affectAllAllies = ParseBool(data[i + 15]);
            
            effects.Add(effect);
            
            if (showDetailedLogs)
            {
                Debug.Log($"     효과 파싱: {effect.effectType} (스탯:{effect.statType}, 특수:{effect.specialEffect})");
            }
        }
        
        return effects;
    }

    private bool showDetailedLogs = false;

    private bool ParseBool(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;
        
        string trimmed = value.Trim().ToUpper();
        return trimmed == "TRUE" || trimmed == "1" || trimmed == "YES";
    }

    private int SafeParseInt(string value, int defaultValue = 0)
    {
        if (string.IsNullOrWhiteSpace(value))
            return defaultValue;
        
        if (int.TryParse(value.Trim(), out int result))
            return result;
        
        Debug.LogWarning($"Failed to parse int: '{value}', using default: {defaultValue}");
        return defaultValue;
    }

    private float SafeParseFloat(string value, float defaultValue = 0f)
    {
        if (string.IsNullOrWhiteSpace(value))
            return defaultValue;
        
        if (float.TryParse(value.Trim(), out float result))
            return result;
        
        Debug.LogWarning($"Failed to parse float: '{value}', using default: {defaultValue}");
        return defaultValue;
    }

    private SkillDataSO LoadSkill(string skillID)
    {
        string path = $"{skillOutputPath}{skillID}.asset";
        return AssetDatabase.LoadAssetAtPath<SkillDataSO>(path);
    }

    private PassiveSkillDataSO LoadPassiveSkill(string skillID)
    {
        string path = $"{passiveSkillOutputPath}{skillID}.asset";
        return AssetDatabase.LoadAssetAtPath<PassiveSkillDataSO>(path);
    }
}
#endif