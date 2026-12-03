using System;
using System.Collections.Generic;
using System.Text;


namespace LogicSimulator.Models
{
    public class Element
    {
        public int Id { get; set; }
        public GateType Type { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public List<int> InputIds { get; set; } = new();
        public bool State { get; set; }
    }

}



