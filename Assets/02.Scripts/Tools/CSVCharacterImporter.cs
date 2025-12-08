#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// CSV를 통해 CharacterDataSO, SkillDataSO, PassiveSkillDataSO, EvolutionDataSO를 생성하는 에디터 도구
/// </summary>
public class CSVCharacterImporter : EditorWindow
{
    private TextAsset characterCSV;
    private TextAsset skillCSV;
    private TextAsset passiveSkillCSV;
    private TextAsset evolutionCSV;
    
    private string characterOutputPath = "Assets/Resources/Characters/";
    private string spiritOutputPath = "Assets/Resources/Characters/Spirits/";
    private string evolutionOutputPath = "Assets/Resources/Characters/Spirits/Evolution/";
    private string followerOutputPath = "Assets/Resources/Characters/Followers/";
    private string skillOutputPath = "Assets/Resources/Skills/";
    private string passiveSkillOutputPath = "Assets/Resources/Skills/Passive/";
    private string evolutionDataOutputPath = "Assets/Resources/Evolutions/";

    [MenuItem("Tools/CSV Character Importer")]
    public static void ShowWindow()
    {
        GetWindow<CSVCharacterImporter>("CSV Character Importer");
    }

    private void OnEnable()
    {
        // Resources/CSV/ 폴더에서 자동으로 CSV 파일 로드
        AutoLoadCSVFiles();
    }

    private void AutoLoadCSVFiles()
    {
        characterCSV = Resources.Load<TextAsset>("CSV/Characters");
        skillCSV = Resources.Load<TextAsset>("CSV/Skills");
        passiveSkillCSV = Resources.Load<TextAsset>("CSV/PassiveSkills");
        evolutionCSV = Resources.Load<TextAsset>("CSV/Evolution");
        
        if (characterCSV != null) Debug.Log("✅ Characters.csv 자동 로드 완료");
        if (skillCSV != null) Debug.Log("✅ Skills.csv 자동 로드 완료");
        if (passiveSkillCSV != null) Debug.Log("✅ PassiveSkills.csv 자동 로드 완료");
        if (evolutionCSV != null) Debug.Log("✅ Evolution.csv 자동 로드 완료");
    }

    private void OnGUI()
    {
        GUILayout.Label("CSV Character Importer", EditorStyles.boldLabel);
        
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("CSV 파일은 Resources/CSV/ 폴더에서 자동으로 로드됩니다.", MessageType.Info);
        EditorGUILayout.Space();
        
        // CSV 파일 표시 (읽기 전용)
        GUI.enabled = false;
        characterCSV = (TextAsset)EditorGUILayout.ObjectField("Characters.csv", characterCSV, typeof(TextAsset), false);
        skillCSV = (TextAsset)EditorGUILayout.ObjectField("Skills.csv", skillCSV, typeof(TextAsset), false);
        passiveSkillCSV = (TextAsset)EditorGUILayout.ObjectField("PassiveSkills.csv", passiveSkillCSV, typeof(TextAsset), false);
        evolutionCSV = (TextAsset)EditorGUILayout.ObjectField("Evolution.csv", evolutionCSV, typeof(TextAsset), false);
        GUI.enabled = true;
        
        EditorGUILayout.Space(10);
        
        // 임포트 버튼들
        if (GUILayout.Button("1. Import Skills", GUILayout.Height(30)))
        {
            if (skillCSV != null)
                ImportSkills();
            else
                Debug.LogError("❌ Skills.csv가 없습니다! Resources/CSV/ 폴더를 확인하세요.");
        }
        
        if (GUILayout.Button("2. Import Passive Skills", GUILayout.Height(30)))
        {
            if (passiveSkillCSV != null)
                ImportPassiveSkills();
            else
                Debug.LogError("❌ PassiveSkills.csv가 없습니다!");
        }
        
        if (GUILayout.Button("3. Import Evolution Data", GUILayout.Height(30)))
        {
            if (evolutionCSV != null)
                ImportEvolutions();
            else
                Debug.LogError("❌ Evolution.csv가 없습니다!");
        }
        
        if (GUILayout.Button("4. Import Characters", GUILayout.Height(30)))
        {
            if (characterCSV != null)
                ImportCharacters();
            else
                Debug.LogError("❌ Characters.csv가 없습니다!");
        }
        
        EditorGUILayout.Space(10);
        
        if (GUILayout.Button("🚀 Import All (전체 임포트)", GUILayout.Height(40)))
        {
            if (skillCSV != null && passiveSkillCSV != null && evolutionCSV != null && characterCSV != null)
            {
                ImportSkills();
                ImportPassiveSkills();
                ImportEvolutions();
                ImportCharacters();
                Debug.Log("✅ 전체 임포트 완료!");
            }
            else
            {
                Debug.LogError("❌ 일부 CSV 파일이 없습니다!");
            }
        }
        
        EditorGUILayout.Space(10);
        EditorGUILayout.HelpBox("순서: Skills → Passive Skills → Evolution → Characters", MessageType.Warning);
    }

    // ============================================
    // 스킬 임포트
    // ============================================
    
    private void ImportSkills()
    {
        if (!Directory.Exists(skillOutputPath))
            Directory.CreateDirectory(skillOutputPath);

        string[] lines = skillCSV.text.Split('\n');
        int successCount = 0;
        
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            
            string[] data = ParseCSVLine(lines[i]);
            if (data.Length < 7) continue;

            SkillDataSO skill = CreateInstance<SkillDataSO>();
            
            skill.skillID = data[0].Trim();
            skill.skillName = data[1].Trim();
            skill.description = data[2].Trim();
            skill.skillType = ParseEnum<SkillType>(data[3]);
            skill.targetType = ParseEnum<SkillTargetType>(data[4]);
            skill.priority = SafeParseInt(data[5], 0);
            skill.activationChance = SafeParseFloat(data[6], 1f);
            
            // 스킬 효과 파싱 (7번 인덱스부터)
            if (data.Length > 7)
            {
                skill.effects = ParseSkillEffects(data, 7);
            }

            string path = $"{skillOutputPath}{skill.skillID}.asset";
            AssetDatabase.CreateAsset(skill, path);
            successCount++;
        }
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"✅ 스킬 임포트 완료! ({successCount}개)");
    }

    // ============================================
    // 패시브 스킬 임포트
    // ============================================
    
    private void ImportPassiveSkills()
    {
        if (!Directory.Exists(passiveSkillOutputPath))
            Directory.CreateDirectory(passiveSkillOutputPath);

        string[] lines = passiveSkillCSV.text.Split('\n');
        int successCount = 0;
        
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            
            string[] data = ParseCSVLine(lines[i]);
            if (data.Length < 7) continue;

            PassiveSkillDataSO passive = CreateInstance<PassiveSkillDataSO>();
            
            passive.passiveID = data[0].Trim();
            passive.passiveName = data[1].Trim();
            passive.description = data[2].Trim();
            passive.triggerType = ParseEnum<PassiveTriggerType>(data[3]);
            passive.priority = SafeParseInt(data[4], 0);
            passive.targetType = ParseEnum<SkillTargetType>(data[5]);
            passive.activationChance = SafeParseFloat(data[6], 1f);
            
            // 조건 파싱 (7번 인덱스부터 5개 필드)
            if (data.Length > 11)
            {
                passive.conditions = ParsePassiveConditions(data, 7);
            }
            
            // 효과 파싱 (12번 인덱스부터)
            if (data.Length > 12)
            {
                passive.effects = ParseSkillEffects(data, 12);
            }

            string path = $"{passiveSkillOutputPath}{passive.passiveID}.asset";
            AssetDatabase.CreateAsset(passive, path);
            successCount++;
        }
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"✅ 패시브 스킬 임포트 완료! ({successCount}개)");
    }

    // ============================================
    // 진화 데이터 임포트
    // ============================================
    
    private void ImportEvolutions()
    {
        if (!Directory.Exists(evolutionDataOutputPath))
            Directory.CreateDirectory(evolutionDataOutputPath);

        string[] lines = evolutionCSV.text.Split('\n');
        int successCount = 0;
        
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            
            string[] data = ParseCSVLine(lines[i]);
            if (data.Length < 7) continue;

            EvolutionDataSO evolution = CreateInstance<EvolutionDataSO>();
            
            evolution.fromType = ParseEnum<EvolutionType>(data[0]);
            evolution.toType = ParseEnum<EvolutionType>(data[1]);
            evolution.bonusAttack = SafeParseInt(data[2], 0);
            evolution.bonusHealth = SafeParseInt(data[3], 0);
            evolution.bonusSpeed = SafeParseInt(data[4], 0);
            evolution.description = data[5].Trim();
            
            // 진화 조건 파싱 (6번 인덱스부터)
            if (data.Length > 6)
            {
                evolution.conditions = ParseEvolutionConditions(data, 6);
            }

            string path = $"{evolutionDataOutputPath}Evolution_{evolution.fromType}_to_{evolution.toType}.asset";
            AssetDatabase.CreateAsset(evolution, path);
            successCount++;
        }
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"✅ 진화 데이터 임포트 완료! ({successCount}개)");
    }

    // ============================================
    // 캐릭터 임포트
    // ============================================
    
    private void ImportCharacters()
    {
        // 필요한 폴더 생성
        if (!Directory.Exists(spiritOutputPath)) Directory.CreateDirectory(spiritOutputPath);
        if (!Directory.Exists(evolutionOutputPath)) Directory.CreateDirectory(evolutionOutputPath);
        if (!Directory.Exists(followerOutputPath)) Directory.CreateDirectory(followerOutputPath);

        string[] lines = characterCSV.text.Split('\n');
        int successCount = 0;
        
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
            character.buyCost = SafeParseInt(data[4], 3);
            character.baseAttack = SafeParseInt(data[5], 10);
            character.baseHealth = SafeParseInt(data[6], 15);
            character.baseSpeed = SafeParseInt(data[7], 8);
            character.skillDescription = data[8].Trim();
            
            // 속성 (9)
            if (data.Length > 9 && !string.IsNullOrWhiteSpace(data[9]))
            {
                string[] elements = data[9].Split('|');
                foreach (var elem in elements)
                {
                    if (!string.IsNullOrWhiteSpace(elem))
                        character.elements.Add(ParseEnum<ElementType>(elem.Trim()));
                }
            }
            
            // 스킬 ID 목록 (10)
            if (data.Length > 10 && !string.IsNullOrWhiteSpace(data[10]))
            {
                string[] skillIDs = data[10].Split('|');
                foreach (var skillID in skillIDs)
                {
                    if (string.IsNullOrWhiteSpace(skillID)) continue;
                    var skill = LoadSkill(skillID.Trim());
                    if (skill != null)
                        character.skills.Add(skill);
                }
            }
            
            // 패시브 스킬 ID 목록 (11)
            if (data.Length > 11 && !string.IsNullOrWhiteSpace(data[11]))
            {
                string[] passiveIDs = data[11].Split('|');
                foreach (var passiveID in passiveIDs)
                {
                    if (string.IsNullOrWhiteSpace(passiveID)) continue;
                    var passive = LoadPassiveSkill(passiveID.Trim());
                    if (passive != null)
                        character.passiveSkills.Add(passive);
                }
            }

            // 캐릭터 타입과 진화 타입에 따라 경로 결정
            string path = GetCharacterOutputPath(character);
            AssetDatabase.CreateAsset(character, path);
            successCount++;
        }
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"✅ 캐릭터 임포트 완료! ({successCount}개)");
    }

    // ============================================
    // 파싱 헬퍼 함수들
    // ============================================
    
    private List<SkillEffect> ParseSkillEffects(string[] data, int startIndex)
    {
        List<SkillEffect> effects = new List<SkillEffect>();
        
        // 효과당 12개 필드
        int fieldsPerEffect = 12;
        
        for (int i = startIndex; i < data.Length; i += fieldsPerEffect)
        {
            if (i >= data.Length || string.IsNullOrWhiteSpace(data[i])) break;
            if (i + fieldsPerEffect - 1 >= data.Length) break;
            
            SkillEffect effect = new SkillEffect
            {
                effectType = ParseEnum<SkillEffectType>(data[i]),
                baseValue = SafeParseInt(data[i + 1], 1),
                scalingValue = SafeParseInt(data[i + 2], 1),
                multiplier = SafeParseFloat(data[i + 3], 1f),
                damageAmount = SafeParseInt(data[i + 4], 5),
                healAmount = SafeParseInt(data[i + 5], 5),
                buffType = ParseEnum<BuffType>(data[i + 6]),
                buffDuration = SafeParseInt(data[i + 7], 2),
                buffStack = SafeParseInt(data[i + 8], 1),
                statType = ParseEnum<StatType>(data[i + 9]),
                statAmount = SafeParseInt(data[i + 10], 5),
                targetCount = SafeParseInt(data[i + 11], 1)
            };
            
            effects.Add(effect);
        }
        
        return effects;
    }
    
    private List<PassiveCondition> ParsePassiveConditions(string[] data, int startIndex)
    {
        List<PassiveCondition> conditions = new List<PassiveCondition>();
        
        // 조건당 5개 필드
        int fieldsPerCondition = 5;
        
        for (int i = startIndex; i < data.Length && i < startIndex + fieldsPerCondition; i += fieldsPerCondition)
        {
            if (i >= data.Length || string.IsNullOrWhiteSpace(data[i])) break;
            
            var conditionType = ParseEnum<PassiveConditionType>(data[i]);
            if (conditionType == PassiveConditionType.None) break;
            
            PassiveCondition condition = new PassiveCondition
            {
                conditionType = conditionType,
                threshold = SafeParseFloat(data[i + 1], 50f),
                count = SafeParseInt(data[i + 2], 1),
                requiredBuff = ParseEnum<BuffType>(data[i + 3]),
                requiredElement = ParseEnum<ElementType>(data[i + 4])
            };
            
            conditions.Add(condition);
        }
        
        return conditions;
    }
    
    private List<EvolutionCondition> ParseEvolutionConditions(string[] data, int startIndex)
    {
        List<EvolutionCondition> conditions = new List<EvolutionCondition>();
        
        // 조건당 8개 필드
        int fieldsPerCondition = 8;
        
        for (int i = startIndex; i < data.Length; i += fieldsPerCondition)
        {
            if (i >= data.Length || string.IsNullOrWhiteSpace(data[i])) break;
            if (i + fieldsPerCondition - 1 >= data.Length) break;
            
            var conditionType = ParseEnum<EvolutionConditionType>(data[i]);
            if (conditionType == EvolutionConditionType.Always && conditions.Count > 0) break;
            
            EvolutionCondition condition = new EvolutionCondition
            {
                conditionType = conditionType,
                statType = ParseEnum<StatType>(data[i + 1]),
                statThreshold = SafeParseInt(data[i + 2], 20),
                requiredElement = ParseEnum<ElementType>(data[i + 3]),
                requiredCount = SafeParseInt(data[i + 4], 3),
                goldAmount = SafeParseInt(data[i + 5], 30),
                refreshCount = SafeParseInt(data[i + 6], 1),
                soulCount = SafeParseInt(data[i + 7], 2)
            };
            
            conditions.Add(condition);
        }
        
        return conditions;
    }

    private string GetCharacterOutputPath(CharacterDataSO character)
    {
        string basePath = "";
        
        if (character.characterType == CharacterType.Spirit)
        {
            // Spirit 타입: 진화 여부에 따라 경로 분리
            if (character.evolutionType == EvolutionType.None || 
                character.evolutionType == EvolutionType.Swordsman ||
                character.evolutionType == EvolutionType.Mage ||
                character.evolutionType == EvolutionType.Researcher ||
                character.evolutionType == EvolutionType.Negotiator)
            {
                basePath = spiritOutputPath;
            }
            else
            {
                basePath = evolutionOutputPath;
            }
        }
        else // Follower
        {
            basePath = followerOutputPath;
        }
        
        return $"{basePath}Character_{character.characterID}.asset";
    }

    // ============================================
    // 유틸리티 함수들
    // ============================================
    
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

    private int SafeParseInt(string value, int defaultValue = 1)
    {
        if (string.IsNullOrWhiteSpace(value))
            return defaultValue;
        
        if (int.TryParse(value.Trim(), out int result))
            return result;
        
        return defaultValue;
    }

    private float SafeParseFloat(string value, float defaultValue = 1f)
    {
        if (string.IsNullOrWhiteSpace(value))
            return defaultValue;
        
        if (float.TryParse(value.Trim(), out float result))
            return result;
        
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