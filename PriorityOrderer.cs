using System;
using System.Collections.Generic;
using System.Text;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace ESK_Testing
{
    public class PriorityOrderer : ITestCaseOrderer
    {
        public IEnumerable<TTestCase> OrderTestCases<TTestCase>(IEnumerable<TTestCase> testCases)
            where TTestCase : ITestCase
        {
            return testCases.OrderBy(test =>
            {
                var attribute = test.TestMethod.Method
                    .GetCustomAttributes(typeof(OrderAttribute))
                    .FirstOrDefault();

                return attribute == null
                    ? int.MaxValue
                    : attribute.GetNamedArgument<int>(nameof(OrderAttribute.Value));
            }).ToList();
        }
    }
}
