using UnityEngine;
using System.Reflection;
using System.Linq;

/// <summary>
/// BackendGameManager의 실제 구조를 확인하는 헬퍼
/// 이 스크립트를 실행하면 BackendGameManager가 어떤 속성/메서드를 가지고 있는지 콘솔에 출력합니다.
/// </summary>
public class ManagerStructureChecker : MonoBehaviour
{
    [ContextMenu("Check BackendGameManager Structure")]
    void CheckManagerStructure()
    {
        var manager = BackendGameManager.Instance;
        
        if (manager == null)
        {
            Debug.LogError("❌ BackendGameManager.Instance가 null입니다. 게임을 실행하세요.");
            return;
        }

        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Debug.Log("<color=cyan><b>BackendGameManager 구조 분석</b></color>");
        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");

        var managerType = manager.GetType();

        // 1. Public Fields
        Debug.Log("\n<color=yellow>【 Public Fields 】</color>");
        var fields = managerType.GetFields(BindingFlags.Public | BindingFlags.Instance);
        foreach (var field in fields)
        {
            Debug.Log($"  {field.FieldType.Name} {field.Name}");
        }

        // 2. Public Properties
        Debug.Log("\n<color=yellow>【 Public Properties 】</color>");
        var properties = managerType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (var prop in properties)
        {
            Debug.Log($"  {prop.PropertyType.Name} {prop.Name}");
        }

        // 3. Public Methods
        Debug.Log("\n<color=yellow>【 Public Methods 】</color>");
        var methods = managerType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        foreach (var method in methods)
        {
            if (!method.IsSpecialName) // getter/setter 제외
            {
                var parameters = string.Join(", ", method.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"));
                Debug.Log($"  {method.ReturnType.Name} {method.Name}({parameters})");
            }
        }

        // 4. currentPlayerDeck 구조
        if (manager.currentPlayerDeck != null)
        {
            Debug.Log("\n<color=yellow>【 currentPlayerDeck 구조 】</color>");
            var deckType = manager.currentPlayerDeck.GetType();
            
            Debug.Log("  Fields:");
            var deckFields = deckType.GetFields(BindingFlags.Public | BindingFlags.Instance);
            foreach (var field in deckFields)
            {
                try
                {
                    var value = field.GetValue(manager.currentPlayerDeck);
                    Debug.Log($"    {field.FieldType.Name} {field.Name} = {value}");
                }
                catch
                {
                    Debug.Log($"    {field.FieldType.Name} {field.Name}");
                }
            }

            Debug.Log("  Properties:");
            var deckProps = deckType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var prop in deckProps)
            {
                try
                {
                    var value = prop.GetValue(manager.currentPlayerDeck);
                    Debug.Log($"    {prop.PropertyType.Name} {prop.Name} = {value}");
                }
                catch
                {
                    Debug.Log($"    {prop.PropertyType.Name} {prop.Name}");
                }
            }
        }

        // 5. config 구조
        Debug.Log("\n<color=yellow>【 config 구조 】</color>");
        try
        {
            var configField = managerType.GetField("config", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (configField != null)
            {
                var config = configField.GetValue(manager);
                if (config != null)
                {
                    var configType = config.GetType();
                    var configFields = configType.GetFields(BindingFlags.Public | BindingFlags.Instance);
                    foreach (var field in configFields)
                    {
                        try
                        {
                            var value = field.GetValue(config);
                            Debug.Log($"    {field.FieldType.Name} {field.Name} = {value}");
                        }
                        catch
                        {
                            Debug.Log($"    {field.FieldType.Name} {field.Name}");
                        }
                    }
                }
            }
            else
            {
                Debug.LogWarning("  config 필드를 찾을 수 없습니다.");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"  config 확인 실패: {e.Message}");
        }

        Debug.Log("\n━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
    }

    [ContextMenu("Check Current Game State")]
    void CheckGameState()
    {
        var manager = BackendGameManager.Instance;
        
        if (manager == null)
        {
            Debug.LogError("❌ BackendGameManager.Instance가 null입니다.");
            return;
        }

        if (manager.currentPlayerDeck == null)
        {
            Debug.LogError("❌ currentPlayerDeck가 null입니다.");
            return;
        }

        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Debug.Log("<color=cyan><b>현재 게임 상태</b></color>");
        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");

        var deck = manager.currentPlayerDeck;
        var deckType = deck.GetType();

        // 모든 public 필드/프로퍼티 출력
        var fields = deckType.GetFields(BindingFlags.Public | BindingFlags.Instance);
        foreach (var field in fields)
        {
            try
            {
                var value = field.GetValue(deck);
                Debug.Log($"{field.Name}: {value}");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"{field.Name}: 읽기 실패 - {e.Message}");
            }
        }

        var props = deckType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (var prop in props)
        {
            try
            {
                if (prop.CanRead)
                {
                    var value = prop.GetValue(deck);
                    Debug.Log($"{prop.Name}: {value}");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"{prop.Name}: 읽기 실패 - {e.Message}");
            }
        }

        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
    }
}
