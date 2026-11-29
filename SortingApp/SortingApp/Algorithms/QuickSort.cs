using System;
using System.Collections.Generic;

namespace SortingApp.Algorithms
{
  public class QuickSort : ISortAlgorithm
  {
    public string Name => "Быстрая";

    /// <summary>
    /// Итеративная быстрая сортировка: нет рекурсии (не бывает StackOverflow
    /// на уже отсортированных данных), опорный элемент выбирается медианой
    /// трёх, лимит итераций действительно соблюдается.
    /// </summary>
    public Tuple<List<double>, int> Sort(
        List<double> data,
        bool ascending,
        Action<List<double>, int> onIteration = null,
        int maxIterations = 0)
    {
      if (data == null) throw new ArgumentNullException(nameof(data));

      var arr = new List<double>(data);
      int iterations = 0;

      onIteration?.Invoke(new List<double>(arr), 0);

      if (arr.Count < 2)
        return Tuple.Create(arr, iterations);

      // Явно храним границы в стеке. Сначала помещаем бо́льшую половину,
      // чтобы в стеке одновременно было не больше O(log n) Interval-ов.
      var stack = new Stack<Tuple<int, int>>();
      stack.Push(Tuple.Create(0, arr.Count - 1));

      while (stack.Count > 0)
      {
        if (maxIterations > 0 && iterations >= maxIterations)
          break;

        var range = stack.Pop();
        int low = range.Item1;
        int high = range.Item2;

        if (low >= high) continue;

        int mid = low + (high - low) / 2;

        // Медиана трёх: low <= mid <= high (для asc) защищает от худшего случая.
        if (Compare(arr[low], arr[mid], ascending) > 0) Swap(arr, low, mid);
        if (Compare(arr[mid], arr[high], ascending) > 0) Swap(arr, mid, high);
        if (Compare(arr[low], arr[mid], ascending) > 0) Swap(arr, low, mid);

        double pivot = arr[mid];
        Swap(arr, mid, high);

        int i = low;
        int j = high - 1;

        while (i <= j)
        {
          while (i <= high && Compare(arr[i], pivot, ascending) < 0) i++;
          while (j >= low && Compare(arr[j], pivot, ascending) > 0) j--;

          if (i <= j)
          {
            Swap(arr, i, j);
            i++;
            j--;
          }
        }

        // i — окончательная позиция опорного элемента.
        Swap(arr, i, high);

        iterations++;
        onIteration?.Invoke(new List<double>(arr), iterations);

        int leftLow = low;
        int leftHigh = i - 1;
        int rightLow = i + 1;
        int rightHigh = high;

        int leftSize = leftHigh - leftLow;
        int rightSize = rightHigh - rightLow;

        // В стеке LIFO: последний добавленный диапазон обрабатывается первым.
        if (leftSize > rightSize)
        {
          if (leftLow < leftHigh) stack.Push(Tuple.Create(leftLow, leftHigh));
          if (rightLow < rightHigh) stack.Push(Tuple.Create(rightLow, rightHigh));
        }
        else
        {
          if (rightLow < rightHigh) stack.Push(Tuple.Create(rightLow, rightHigh));
          if (leftLow < leftHigh) stack.Push(Tuple.Create(leftLow, leftHigh));
        }
      }

      return Tuple.Create(arr, iterations);
    }

    /// <summary>
    /// -1: a должно стоять раньше b; 1: позже; 0: равны.
    /// </summary>
    private static int Compare(double a, double b, bool ascending)
    {
      if (a < b) return ascending ? -1 : 1;
      if (a > b) return ascending ? 1 : -1;
      return 0;
    }

    private static void Swap(List<double> arr, int i, int j)
    {
      if (i == j) return;
      double tmp = arr[i];
      arr[i] = arr[j];
      arr[j] = tmp;
    }
  }
}
