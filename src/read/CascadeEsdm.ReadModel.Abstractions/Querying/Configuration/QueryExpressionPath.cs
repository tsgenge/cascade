using System.Linq.Expressions;
using System.Reflection;

namespace CascadeEsdm.ReadModel.Querying;

public static class QueryExpressionPath
{
    public static string GetPropertyPath(LambdaExpression expression)
    {
        if (expression == null)
            throw new ArgumentNullException(nameof(expression));

        Expression body = expression.Body;
        if (body is UnaryExpression unary && unary.NodeType == ExpressionType.Convert)
            body = unary.Operand;

        var members = new List<string>();
        while (body is MemberExpression memberExpression) {
            if (memberExpression.Member is not PropertyInfo)
                throw new QueryConfigurationException("Only model and filter property expressions are supported.");

            members.Insert(0, memberExpression.Member.Name);
            body = memberExpression.Expression!;
            if (body is UnaryExpression nestedUnary && nestedUnary.NodeType == ExpressionType.Convert)
                body = nestedUnary.Operand;
        }

        if (members.Count == 0 || body is not ParameterExpression)
            throw new QueryConfigurationException("Only direct property access expressions are supported.");

        return string.Join('.', members);
    }
}
