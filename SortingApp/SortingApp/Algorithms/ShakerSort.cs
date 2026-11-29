using System;
using System.Collections.Generic;

namespace SortingApp.Algorithms
{
  public class ShakerSort : ISortAlgorithm
  {
    public string Name => "Шейкерная";

    public Tuple<List<double>, int> Sort(
        List<double> data,
        bool ascending,
        Action<List<double>, int> onIteration = null,
        int maxIterations = 0)
    {
      if (data == null) throw new ArgumentNullException(nameof(data));

      var arr = new List<double>(data);
      int left = 0;
      int right = arr.Count - 1;
      int passes = 0;   // двойной проход (вправо и обратно влево)

      while (left < right)
      {
        bool swapped = false;

        // Проход слева направо
        for (int i = left; i < right; i++)
        {
          bool needSwap = ascending
              ? arr[i] > arr[i + 1]
              : arr[i] < arr[i + 1];

          if (needSwap)
          {
            Swap(arr, i, i + 1);
            swapped = true;
          }
        }
        right--;

        // Проход справа налево
        for (int i = right; i > left; i--)
        {
          bool needSwap = ascending
              ? arr[i - 1] > arr[i]
              : arr[i - 1] < arr[i];

          if (needSwap)
          {
            Swap(arr, i - 1, i);
            swapped = true;
          }
        }
        left++;

        passes++;
        onIteration?.Invoke(new List<double>(arr), passes);

        if (maxIterations > 0 && passes >= maxIterations) break;
        if (!swapped) break;   // массив уже отсортирован
      }

      return Tuple.Create(arr, passes);
    }

    private static void Swap(List<double> arr, int i, int j)
    {
      double tmp = arr[i];
      arr[i] = arr[j];
      arr[j] = tmp;
    }
  }
}
