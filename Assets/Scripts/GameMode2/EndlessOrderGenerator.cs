using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class EndlessOrderGenerator : MonoBehaviour
{
    [Header("Existing Customer Order Assets")]
    [SerializeField] private OrderDefinition[] customerTemplates;

    private readonly System.Random random = new System.Random();

    public bool TryGenerate(
        int difficulty,
        out OrderDefinition generatedOrder)
    {
        generatedOrder = null;
        difficulty = Mathf.Clamp(difficulty, 1, 3);

        List<OrderDefinition> customers =
            new List<OrderDefinition>();

        List<ItemDefinition> pool =
            new List<ItemDefinition>();

        if (customerTemplates != null)
        {
            foreach (OrderDefinition template in customerTemplates)
            {
                if (template == null)
                    continue;

                customers.Add(template);

                if (template.items == null)
                    continue;

                foreach (ItemDefinition item in template.items)
                {
                    if (item == null ||
                        item.width < 1 || item.height < 1 ||
                        item.width > 6 || item.height > 6 ||
                        item.weightGrams < 0 ||
                        pool.Contains(item))
                    {
                        continue;
                    }

                    pool.Add(item);
                }
            }
        }

        int itemCount = difficulty == 1 ? 2 : 3;

        if (customers.Count == 0 || pool.Count < itemCount)
        {
            Debug.LogError(
                "Endless mode needs customer templates and enough unique gifts.",
                this);

            return false;
        }

        int[] boxSizes = { 3, 4, 6 };

        for (int attempt = 0; attempt < 60; attempt++)
        {
            Shuffle(pool);

            ItemDefinition[] items =
                pool.GetRange(0, itemCount).ToArray();

            foreach (int size in boxSizes)
            {
                if (!EndlessPackingSolver.TrySolve(
                    items, size, random, out var solution))
                {
                    continue;
                }

                OrderDefinition customer =
                    customers[random.Next(customers.Count)];

                OrderDefinition order =
                    ScriptableObject.CreateInstance<OrderDefinition>();

                order.name = "Generated Endless Order";
                order.customerName = customer.customerName;
                order.recipient = customer.recipient;
                order.address = customer.address;
                order.items = items;

                // Generated orders have their own practical requests.
                order.storyId = "";
                order.firstVisitStory = "";

                order.requiresExpress =
                    difficulty >= 2 && random.NextDouble() < 0.4;

                order.requiresWard =
                    difficulty >= 3 && random.NextDouble() < 0.4;

                AddPackingRule(order, solution, difficulty);

                int allowance = difficulty == 1
                    ? random.Next(3, 6)
                    : difficulty == 2
                        ? random.Next(1, 4)
                        : random.Next(0, 2);

                order.budget =
                    CalculateCost(order, size) + allowance;

                order.request = BuildRequest(order);

                generatedOrder = order;
                return true;
            }
        }

        Debug.LogError(
            "Could not generate a solvable endless order. " +
            "Check the assigned gifts and their dimensions.",
            this);

        return false;
    }

    private void AddPackingRule(
        OrderDefinition order,
        EndlessPackingSolver.Solution solution,
        int difficulty)
    {
        order.separationRules =
            new OrderDefinition.SeparationRule[0];

        if (difficulty < 2 || random.NextDouble() >= 0.7)
            return;

        int first = random.Next(order.items.Length);

        int second = random.Next(order.items.Length - 1);

        if (second >= first)
            second++;

        // The rule must already work in the verified layout.
        if (EndlessPackingSolver.AreNeighbors(
            solution, first, second))
        {
            order.mustTouchFirst = order.items[first];
            order.mustTouchSecond = order.items[second];
        }
        else
        {
            order.separationRules = new[]
            {
                new OrderDefinition.SeparationRule
                {
                    first = order.items[first],
                    second = order.items[second]
                }
            };
        }
    }

    private static int CalculateCost(
        OrderDefinition order,
        int size)
    {
        int boxPrice = size == 3 ? 3 : size == 4 ? 5 : 7;
        int paddingPrice = size == 3 ? 1 : size == 4 ? 2 : 3;
        int boxWeight = size == 3 ? 100 : size == 4 ? 200 : 300;

        int weight = boxWeight;

        foreach (ItemDefinition item in order.items)
            weight += item.weightGrams;

        int postage = Mathf.CeilToInt(weight / 1000f) * 4;

        int services =
            (order.requiresExpress ? 3 : 0) +
            (order.requiresWard ? 2 : 0);

        // Base prices keep the order affordable without upgrades.
        return boxPrice + paddingPrice + postage + services;
    }

    private static string BuildRequest(OrderDefinition order)
    {
        StringBuilder text = new StringBuilder("Please pack ");

        for (int i = 0; i < order.items.Length; i++)
        {
            if (i > 0)
            {
                text.Append(
                    i == order.items.Length - 1 ? " and " : ", ");
            }

            text.Append(order.items[i].itemName);
        }

        text.Append(".");

        bool hasFragileGift = false;

        foreach (ItemDefinition item in order.items)
        {
            if (item.isFragile)
                hasFragileGift = true;
        }

        if (hasFragileGift)
            text.Append("\nCushion every exposed side of fragile gifts.");

        if (order.mustTouchFirst != null &&
            order.mustTouchSecond != null)
        {
            text.Append(
                $"\nKeep {order.mustTouchFirst.itemName} beside " +
                $"{order.mustTouchSecond.itemName}.");
        }

        foreach (OrderDefinition.SeparationRule rule
                 in order.separationRules)
        {
            text.Append(
                $"\nKeep {rule.first.itemName} apart from " +
                $"{rule.second.itemName}.");
        }

        if (order.requiresExpress)
            text.Append("\nUse Express delivery.");

        if (order.requiresWard)
            text.Append("\nAdd Magical Protection.");

        return text.ToString();
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int other = random.Next(i + 1);

            T temporary = list[i];
            list[i] = list[other];
            list[other] = temporary;
        }
    }
}