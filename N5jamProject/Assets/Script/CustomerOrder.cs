using System;
using System.Collections.Generic;

[Serializable]
public class CustomerOrder
{
    public List<OrderLine> items = new List<OrderLine>();
    public bool IsEmpty => items.Count == 0;
}