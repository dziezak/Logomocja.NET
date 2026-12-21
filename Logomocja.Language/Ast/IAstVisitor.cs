using Logomocja.Language.Lexing;

namespace Logomocja.Language.Ast;

public interface IAstVisitor<out T>
{
    // Program i definicje
    T VisitProgram(ProgramNode node);
    T VisitProcedureDefinition(ProcedureDefinition node);
    T VisitBlock(Block node);

    // Instrukcje
    T VisitAssignmentStatement(AssignmentStatement node);
    T VisitCallStatement(CallStatement node);
    T VisitRunStatement(RunStatement node);
    T VisitIfStatement(IfStatement node);
    T VisitRepeatStatement(RepeatStatement node);
    T VisitTryStatement(TryStatement node);
    T VisitThrowStatement(ThrowStatement node);
    T VisitReturnStatement(ReturnStatement node);
    T VisitBreakStatement(BreakStatement node);
    T VisitContinueStatement(ContinueStatement node);

    // Wyrażenia
    T VisitNumberLiteral(NumberLiteral node);
    T VisitStringLiteral(StringLiteral node);
    T VisitBooleanLiteral(BooleanLiteral node);
    T VisitNullLiteral(NullLiteral node);
    T VisitIdentifierExpression(IdentifierExpression node);
    T VisitInterpolatedString(InterpolatedString node);
    T VisitUnaryExpression(UnaryExpression node);
    T VisitBinaryExpression(BinaryExpression node);
    T VisitCallExpression(CallExpression node);
    T VisitNullableCallExpression(NullableCallExpression node);
    T VisitMemberAccessExpression(MemberAccessExpression node);
    T VisitMemberAssignmentStatement(MemberAssignmentStatement node);
}
