using System.Collections.Generic;
using UnityEngine;

// Единый индекс всех узлов для доступа из рантайма. Держит прямые ссылки на ассеты-ноды
// (сами они могут лежать где угодно). Сам каталог кладётся в Resources, чтобы код боя и
// верстака грузил ноды по id без AssetDatabase. Генерируется в CatalogGenerator.
public class NodeCatalogSO : ScriptableObject
{
    public const string ResourcePath = "NodeCatalog"; // Assets/Resources/NodeCatalog.asset

    public List<NodeSO> nodes = new List<NodeSO>();

    Dictionary<string, NodeSO> map;

    public NodeSO Get(string id)
    {
        if (map == null || map.Count != nodes.Count)
        {
            map = new Dictionary<string, NodeSO>();
            foreach (var n in nodes)
                if (n != null && !map.ContainsKey(n.id)) map[n.id] = n;
        }
        return (!string.IsNullOrEmpty(id) && map.TryGetValue(id, out var node)) ? node : null;
    }

    static NodeCatalogSO instance;
    public static NodeCatalogSO Instance
    {
        get
        {
            if (instance == null) instance = Resources.Load<NodeCatalogSO>(ResourcePath);
            return instance;
        }
    }
}
