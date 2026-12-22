using System;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
#nullable enable

public abstract class InsertResult<T> where T : IComparable<T> {
    public T MinValue {get; set;}
    public InsertResult(T minValue) {
        MinValue = minValue;
    }
}
public class NoChangeInsertResult<T> : InsertResult<T> where T : IComparable<T>{
    public NoChangeInsertResult(T minValue) : base(minValue) {}
}
public class ChildReplaceInsertResult<T> : InsertResult<T> where T : IComparable<T> {
    public Node<T> Child { get; }
    public ChildReplaceInsertResult(T minValue, Node<T> child) : base(minValue) {
        Child = child;
    }
}

public class ExpandInsertResult<T> : InsertResult<T> where T : IComparable<T> {
    public Node<T> LeftNode { get; }
    public Node<T> RightNode { get; }
    public ExpandInsertResult(T minValue, Node<T> leftNode, Node<T> rightNode) : base(minValue) {
        LeftNode = leftNode;
        RightNode = rightNode;
    }
}
public abstract class DeleteResult<T> where T : IComparable<T> {
    public T MinValue {get; set;}
    public DeleteResult(T minValue) {
        MinValue = minValue;
    }
}
public class NoChangeDeleteResult<T> : DeleteResult<T> where T : IComparable<T>{
    public NoChangeDeleteResult(T minValue) : base(minValue) {}
}
public class ChildReplaceDeleteResult<T> : DeleteResult<T> where T : IComparable<T> {
    public Node<T> Child { get; }
    public ChildReplaceDeleteResult(T minValue, Node<T> child) : base(minValue) {
        Child = child;
    }
}
public class RebalanceDeleteResult<T> : DeleteResult<T> where T : IComparable<T> {
    public Node<T>? Child { get; }
    public RebalanceDeleteResult(T minValue, Node<T>? child) : base(minValue) {
        Child = child;
    }
}
public abstract class Node<T> where T : IComparable<T> {
    public Node<T>? LeftNeighbour { get; set; }
    public Node<T>? RightNeighbour { get; set; }
    public T RightValue { get; set; }
    public T MinimumValue {get; set;}
    public T MaximumValue {get; set;}
    public Node<T>? LeftChild { get; set; }
    public Node<T>? RightChild { get; set; }
    public Node<T>? Parent { get; set; }
    public bool IsLeaf => (LeftChild == null) && (RightChild == null);
    public Node(T rightValue) {
        RightValue = rightValue;
        LeftNeighbour = null;
        RightNeighbour = null;
        LeftChild = null;
        RightChild = null;
        Parent = null;
        MinimumValue = rightValue;
        MaximumValue = rightValue;
    }
    public abstract Node<T>? Search(T value);
    public abstract InsertResult<T> Insert(T value);
    public abstract DeleteResult<T> Delete(T value);
	public abstract string _DeepPrint_();
    public abstract string _ShallowPrint_();
	
    public T Maximum() {
        return MaximumValue;
    }
    public T Minimum() {
        return MinimumValue;
    }

    public static void Unlink(Node<T> node) {
        if (node.LeftNeighbour != null) node.LeftNeighbour!.RightNeighbour = node.RightNeighbour;
        if (node.RightNeighbour != null) node.RightNeighbour!.LeftNeighbour = node.LeftNeighbour;
    }
    public static void Link(Node<T>? left, Node<T>? right) {
        if (left != null) left.RightNeighbour = right;
        if (right != null) right.LeftNeighbour = left;
    }
}

public class Node_2<T> : Node<T> where T : IComparable<T> {
    public Node_2(T rightValue) : base(rightValue) { }
    public static Node_2<T> Of(Node<T> left, Node<T> right) {
        Node_2<T> node = new Node_2<T>(right.Minimum());
        node.LeftChild = left;
        node.RightChild = right;
        left.Parent = node;
        right.Parent = node;
        Link(left, right);
        node.MinimumValue = left.Minimum();
        node.MaximumValue = right.Maximum();
        return node;
    }
    public override Node<T>? Search(T value) {
        int comparison = Comparer<T>.Default.Compare(value, RightValue);
        if (IsLeaf && comparison == 0) return this;
        if (value.CompareTo(RightValue) < 0) {
            return LeftChild?.Search(value);
        } else {
            return RightChild?.Search(value);
        }
    }
    public override InsertResult<T> Insert(T value) {
        int comparison = Comparer<T>.Default.Compare(value, RightValue);
        bool isLeft = comparison < 0;
        if (IsLeaf) {
            Node_3<T> newNode = isLeft ? new Node_3<T>(value, RightValue) : new Node_3<T>(RightValue, value);
            Link(LeftNeighbour, newNode);
            Link(newNode, RightNeighbour);
            return new ChildReplaceInsertResult<T>(newNode.Minimum(), newNode);
        }

        var result = isLeft ? LeftChild!.Insert(value) : RightChild!.Insert(value);
        switch (result) {
            case NoChangeInsertResult<T> noChange:
                if (isLeft) MinimumValue = noChange.MinValue;
                else {
                    Debug.Assert(Comparer<T>.Default.Compare(noChange.MinValue, RightValue) == 0, "Insert result minimum value does not match node's right value.");
                    MaximumValue = RightChild!.Maximum();
                }
                return new NoChangeInsertResult<T>(Minimum());
            case ChildReplaceInsertResult<T> childReplace:
                if (isLeft) {
                    LeftChild = childReplace.Child;
                    LeftChild!.Parent = this;
                    MinimumValue = childReplace.MinValue;
                } else {
                    RightChild = childReplace.Child;
                    RightChild!.Parent = this;
                    MaximumValue = RightChild.Maximum();
                }
                return new NoChangeInsertResult<T>(Minimum());
            case ExpandInsertResult<T> expand:
                Node_3<T> newNode = isLeft ? Node_3<T>.Of(expand.LeftNode, expand.RightNode, RightChild!) 
                    : Node_3<T>.Of(LeftChild!, expand.LeftNode, expand.RightNode);
                Link(LeftNeighbour, newNode);
                Link(newNode, RightNeighbour);
                return new ChildReplaceInsertResult<T>(newNode.Minimum(), newNode);
            default:
                throw new InvalidOperationException("Unknown InsertResult type.");
        }
    }

    public override DeleteResult<T> Delete(T value) {
        int comparison = Comparer<T>.Default.Compare(value, RightValue);
        bool isLeft = comparison < 0;
        if (IsLeaf) {
            if (comparison == 0) {
                Unlink(this);
                return new RebalanceDeleteResult<T>(Minimum(), null);
            }
            return new NoChangeDeleteResult<T>(Minimum());
        }
        var result = isLeft ? LeftChild!.Delete(value) : RightChild!.Delete(value);
        switch (result) {
            case NoChangeDeleteResult<T> noChange:
                if (isLeft) MinimumValue = noChange.MinValue;
                else {
                    Debug.Assert(Comparer<T>.Default.Compare(noChange.MinValue, RightValue) == 0, "Delete result minimum value does not match node's right value.");
                    RightValue = noChange.MinValue;
                    MaximumValue = RightChild!.Maximum();
                }
                return new NoChangeDeleteResult<T>(Minimum());
            case ChildReplaceDeleteResult<T> childReplace:
                if (isLeft) {
                    LeftChild = childReplace.Child;
                    LeftChild!.Parent = this;
                    MinimumValue = childReplace.MinValue;
                } else {
                    RightChild = childReplace.Child;
                    RightChild!.Parent = this;
                    RightValue = childReplace.MinValue;
                    MaximumValue = RightChild.Maximum();
                }
                return new NoChangeDeleteResult<T>(Minimum());
            case RebalanceDeleteResult<T> rebalance:
                if (rebalance.Child == null) {
                    Node<T> remaining = isLeft ? RightChild! : LeftChild!;
                    Link(LeftNeighbour, RightNeighbour);
                    return new RebalanceDeleteResult<T>(remaining.Minimum(), remaining);
                } else {
                   if (isLeft) return RightChild is Node_3<T> ? RebalanceBorrowFromRight(rebalance.Child) : RebalanceMergeWithRight(rebalance.Child);
                   else return LeftChild is Node_3<T> ? RebalanceBorrowFromLeft(rebalance.Child) : RebalanceMergeWithLeft(rebalance.Child);
                }
			 default:
                throw new InvalidOperationException("Unknown DeleteResult type.");
        }
    }

    public DeleteResult<T> RebalanceBorrowFromLeft(Node<T> node) {
        Node_3<T> leftChild = (Node_3<T>)LeftChild!;

        Node_2<T> left = Node_2<T>.Of(leftChild.LeftChild!, leftChild.MiddleChild!);
        Node_2<T> right = Node_2<T>.Of(leftChild.RightChild!, node);
        Node_2<T> newNode = Node_2<T>.Of(left, right);
        Link(leftChild.LeftNeighbour, left);
        Link(right, leftChild.RightNeighbour);
        Link(LeftNeighbour, newNode);
        Link(newNode, RightNeighbour);
        return new ChildReplaceDeleteResult<T>(newNode.Minimum(), newNode);
    }
    public DeleteResult<T> RebalanceBorrowFromRight(Node<T> node) {
        Node_3<T> rightChild = (Node_3<T>)RightChild!;

        Node_2<T> left = Node_2<T>.Of(node, rightChild.LeftChild!);
        Node_2<T> right = Node_2<T>.Of(rightChild.MiddleChild!, rightChild.RightChild!);
        Node_2<T> newNode = Node_2<T>.Of(left, right);
        Link(rightChild.LeftNeighbour, left);
        Link(right, rightChild.RightNeighbour);
        Link(LeftNeighbour, newNode);
        Link(newNode, RightNeighbour);
        return new ChildReplaceDeleteResult<T>(newNode.Minimum(), newNode);
    }
    public DeleteResult<T> RebalanceMergeWithLeft(Node<T> node) {
        Node_2<T> leftChild = (Node_2<T>)LeftChild!;

        Node_3<T> newNode = Node_3<T>.Of(leftChild.LeftChild!, leftChild.RightChild!, node);
        Link(leftChild.LeftNeighbour, newNode);
        Link(newNode, leftChild.RightNeighbour);
        Link(LeftNeighbour, RightNeighbour);
        return new RebalanceDeleteResult<T>(newNode.Minimum(), newNode);
    }
    public DeleteResult<T> RebalanceMergeWithRight(Node<T> node) {
        Node_2<T> rightChild = (Node_2<T>)RightChild!;

        Node_3<T> newNode = Node_3<T>.Of(node, rightChild.LeftChild!, rightChild.RightChild!);
        Link(rightChild.LeftNeighbour, newNode);
        Link(newNode, rightChild.RightNeighbour);
        Link(LeftNeighbour, RightNeighbour);
        return new RebalanceDeleteResult<T>(newNode.Minimum(), newNode);
    }
	
	public override string _DeepPrint_() {
		string node = $"[{RightValue}]";
		if (IsLeaf) return node;
		string[] left = LeftChild!._DeepPrint_().Split(new[] {"\r\n", "\r", "\n"}, StringSplitOptions.None);
		string[] right = RightChild!._DeepPrint_().Split(new[] {"\r\n", "\r", "\n"}, StringSplitOptions.None);
		string print = $"{new string(' ', left[0].Length)}{node}{new string(' ', right[0].Length)}\n";
		for (int i = 0; i < left.Length; i++) {
			print += $"{left[i]}{new string(' ', node.Length)}{right[i]}\n";
		}
		return print;		
	}

    public override string _ShallowPrint_() {
        return $"[{RightValue}]";
    }
}

public class Node_3<T> : Node<T> where T : IComparable<T> {
    public T MiddleValue { get; set; }
    public Node<T>? MiddleChild { get; set; }
    public Node_3(T middleValue, T rightValue) : base(rightValue) {
        MiddleValue = middleValue;
        MiddleChild = null;
        MinimumValue = middleValue;
        MaximumValue = rightValue;
    }

    public static Node_3<T> Of(Node<T> left, Node<T> middle, Node<T> right) {
        Node_3<T> node = new Node_3<T>(middle.Minimum(), right.Minimum());
        node.LeftChild = left;
        node.MiddleChild = middle;
        node.RightChild = right;
        Link(left, middle);
        Link(middle, right);
        left.Parent = node;
        middle.Parent = node;
        right.Parent = node;
        node.MinimumValue = left.Minimum();
        node.MaximumValue = right.Maximum();
        return node;
    }
    public override Node<T>? Search(T value) {
        int comparisonMiddle = Comparer<T>.Default.Compare(value, MiddleValue);
        int comparisonRight = Comparer<T>.Default.Compare(value, RightValue);
        bool isLeft = comparisonMiddle < 0;
        bool isMiddle = comparisonMiddle >= 0 && comparisonRight < 0;
        if (IsLeaf && (comparisonRight == 0 || comparisonMiddle == 0)) return this;
        if (isLeft) {
            return LeftChild?.Search(value);
        } else if (isMiddle) {
            return MiddleChild?.Search(value);
        } else {
            return RightChild?.Search(value);
        }
    }
     public override InsertResult<T> Insert(T value) {
        int comparisonMiddle = Comparer<T>.Default.Compare(value, MiddleValue);
        int comparisonRight = Comparer<T>.Default.Compare(value, RightValue);
        bool isLeft = comparisonMiddle < 0;
        bool isMiddle = comparisonMiddle >= 0 && comparisonRight < 0;
        if (IsLeaf) {
            if (isLeft) {
                Node_2<T> leftNode = new Node_2<T>(value);
                Link(LeftNeighbour, leftNode);
                Link(leftNode, this);
                return new ExpandInsertResult<T>(value, leftNode, this);
            } else if (isMiddle) {
                Node_3<T> leftNode = new Node_3<T>(MiddleValue, value);
                Node_2<T> rightNode = new Node_2<T>(RightValue);
                Link(LeftNeighbour, leftNode);
                Link(leftNode, rightNode);
                Link(rightNode, RightNeighbour);
                return new ExpandInsertResult<T>(MiddleValue, leftNode, rightNode);
            } else {
                Node_2<T> rightNode = new Node_2<T>(value);
                Link(rightNode, RightNeighbour);
                Link(this, rightNode);
                return new ExpandInsertResult<T>(MiddleValue, this, rightNode);
            }
        }

        var result = isLeft ? LeftChild!.Insert(value) : isMiddle ? MiddleChild!.Insert(value) : RightChild!.Insert(value);
        switch (result) {
            case NoChangeInsertResult<T> noChange:
                if (isLeft) MinimumValue = noChange.MinValue;
                else if (isMiddle) Debug.Assert(Comparer<T>.Default.Compare(noChange.MinValue, MiddleValue) == 0, "Insert result minimum value does not match node's middle value.");
                else {
                    Debug.Assert(Comparer<T>.Default.Compare(noChange.MinValue, RightValue) == 0, "Insert result minimum value does not match node's right value.");
                    MaximumValue = RightChild!.Maximum();
                }
                return new NoChangeInsertResult<T>(Minimum());
            case ChildReplaceInsertResult<T> childReplace: // linking already handled by process creating the childReplace result
                if (isLeft) {
                    LeftChild = childReplace.Child;
                    LeftChild!.Parent = this;
                    MinimumValue = childReplace.MinValue;
                } else if (isMiddle) {
                    MiddleChild = childReplace.Child;
                    MiddleChild!.Parent = this;
                } else {
                    RightChild = childReplace.Child;
                    RightChild!.Parent = this;
                    MaximumValue = RightChild.Maximum();
                }
                return new NoChangeInsertResult<T>(Minimum());
            case ExpandInsertResult<T> expand:
                Node_2<T> leftNode, rightNode;
                if (isLeft) {
                    leftNode = Node_2<T>.Of(expand.LeftNode, expand.RightNode);
                    rightNode = Node_2<T>.Of(MiddleChild!, RightChild!);
                } else if (isMiddle) {
                    leftNode = Node_2<T>.Of(LeftChild!, expand.LeftNode);
                    rightNode = Node_2<T>.Of(expand.RightNode, RightChild!);
                } else {
                    leftNode = Node_2<T>.Of(LeftChild!, MiddleChild!);
                    rightNode = Node_2<T>.Of(expand.LeftNode, expand.RightNode);
                }
                Link(leftNode, rightNode);
                Link(rightNode, RightNeighbour);
                Link(LeftNeighbour, leftNode);
                return new ExpandInsertResult<T>(leftNode.Minimum(), leftNode, rightNode);
            default:
                throw new InvalidOperationException("Unknown InsertResult type.");
        }
    }


    public override DeleteResult<T> Delete(T value) {
        int comparisonMiddle = Comparer<T>.Default.Compare(value, MiddleValue);
        int comparisonRight = Comparer<T>.Default.Compare(value, RightValue);
        bool isLeft = comparisonMiddle < 0;
        bool isMiddle = comparisonMiddle >= 0 && comparisonRight < 0;
        if (IsLeaf) {
            T minValue;
            Node_2<T> newNode;
            if (comparisonMiddle == 0) {
                newNode = new Node_2<T>(RightValue);
                minValue = RightValue;
            } else if (comparisonRight == 0) {
                newNode = new Node_2<T>(MiddleValue);
                minValue = MiddleValue; 
            } else return new NoChangeDeleteResult<T>(Minimum());
            Link(LeftNeighbour, newNode);
            Link(newNode, RightNeighbour);
            return new ChildReplaceDeleteResult<T>(minValue, newNode);
        }

        var result = isLeft ? LeftChild!.Delete(value) : isMiddle ? MiddleChild!.Delete(value) : RightChild!.Delete(value);
        switch (result) {
            case NoChangeDeleteResult<T> noChange:
                if (isLeft) MinimumValue = noChange.MinValue;
                else {
                    Debug.Assert(Comparer<T>.Default.Compare(noChange.MinValue, RightValue) == 0, "Delete result minimum value does not match node's right value.");
                    RightValue = noChange.MinValue;
                    MaximumValue = RightChild!.Maximum();
                }
                return new NoChangeDeleteResult<T>(Minimum());
            case ChildReplaceDeleteResult<T> childReplace:
                if (isLeft) {
                    Link(LeftChild!.LeftNeighbour, childReplace.Child);
                    LeftChild = childReplace.Child;
                    Link(childReplace.Child, MiddleChild);
                    LeftChild!.Parent = this;
                    MinimumValue = childReplace.MinValue;
                } else if (isMiddle) {
                    MiddleChild = childReplace.Child;
                    Link(LeftChild, MiddleChild);
                    Link(MiddleChild, RightChild);
                    MiddleChild!.Parent = this;
                    MiddleValue = childReplace.MinValue;
                } else {
                    Link(childReplace.Child, RightChild!.RightNeighbour);
                    RightChild = childReplace.Child;
                    Link(MiddleChild, RightChild);
                    RightValue = childReplace.MinValue;
                    RightChild!.Parent = this;
                    MaximumValue = RightChild.Maximum();
                }
                return new NoChangeDeleteResult<T>(Minimum());
            case RebalanceDeleteResult<T> rebalance:
                if (rebalance.Child == null) {
                    Node_2<T> newNode = isLeft ? Node_2<T>.Of(MiddleChild!, RightChild!)
                        : isMiddle ? Node_2<T>.Of(LeftChild!, RightChild!)
                        : Node_2<T>.Of(LeftChild!, MiddleChild!);
                    Link(LeftChild!.LeftNeighbour, newNode.LeftChild);
                    Link(newNode.RightChild, RightChild!.RightNeighbour);
                    Link(LeftNeighbour, newNode);
                    Link(newNode, RightNeighbour);
                    return new ChildReplaceDeleteResult<T>(newNode.Minimum(), newNode);
                } else {
                    if (isLeft) return MiddleChild is Node_3<T> ? BorrowFromMiddle(rebalance.Child, true) : MergeWithMiddle(rebalance.Child, true);
                    else if (isMiddle) {
                        if (LeftChild is Node_3<T>) return BorrowToMiddle(rebalance.Child, true);
                        else if (RightChild is Node_3<T>) return BorrowToMiddle(rebalance.Child, false);
                        else return MergeToMiddle(rebalance.Child, true);
                    } else {
                        return MiddleChild is Node_3<T> ? BorrowFromMiddle(rebalance.Child, false) : MergeWithMiddle(rebalance.Child, false);
                    }
                }
            default:
                throw new InvalidOperationException("Unknown DeleteResult type."); 
        }
    }
    public DeleteResult<T> BorrowFromMiddle(Node<T> node, bool toLeft) {
		Node_2<T> middle;
		Node_3<T> newNode;
        Node_3<T> middleChild = (Node_3<T>)MiddleChild!;
        if (toLeft) {
            Link(node, middleChild.LeftChild);
            Node_2<T> left = Node_2<T>.Of(node, middleChild.LeftChild!);
            middle = Node_2<T>.Of(middleChild.MiddleChild!, middleChild.RightChild!);
            newNode = Node_3<T>.Of(left, middle, RightChild!);
            Link(middleChild.LeftNeighbour, left);
            Link(LeftNeighbour, newNode);
            Link(newNode, RightNeighbour);
            return new ChildReplaceDeleteResult<T>(newNode.Minimum(), newNode);
        }
        Link(middleChild.RightChild, node);
        middle = Node_2<T>.Of(middleChild.LeftChild!, middleChild.MiddleChild!);
        Node_2<T> right = Node_2<T>.Of(middleChild.RightChild!, node);
        newNode = Node_3<T>.Of(LeftChild!, middle, right);
        Link(right, middleChild.RightNeighbour);
        Link(LeftNeighbour, newNode);
        Link(newNode, RightNeighbour);
        return new ChildReplaceDeleteResult<T>(newNode.Minimum(), newNode);
    }
    public DeleteResult<T> BorrowToMiddle(Node<T> node, bool fromLeft) {
		Node_2<T> middle;
		Node_3<T> newNode;
        if (fromLeft) {
            Node_3<T> leftChild = (Node_3<T>)LeftChild!;
            Node_2<T> left = Node_2<T>.Of(leftChild.LeftChild!, leftChild.MiddleChild!);
            middle = Node_2<T>.Of(leftChild.RightChild!, node);
            newNode = Node_3<T>.Of(left, middle, RightChild!);
            Link(leftChild.LeftNeighbour, left);
            Link(LeftNeighbour, newNode);
            Link(newNode, RightNeighbour);
            return new ChildReplaceDeleteResult<T>(newNode.Minimum(), newNode);
        }
        Node_3<T> rightChild = (Node_3<T>)RightChild!;
        middle = Node_2<T>.Of(node, rightChild.LeftChild!);
        Node_2<T> right = Node_2<T>.Of(rightChild.MiddleChild!, rightChild.RightChild!);
        newNode = Node_3<T>.Of(LeftChild!, middle, right);
        Link(right, rightChild.RightNeighbour);
        Link(LeftNeighbour, newNode);
        Link(newNode, RightNeighbour);
        return new ChildReplaceDeleteResult<T>(newNode.Minimum(), newNode);
    }

    public DeleteResult<T> MergeWithMiddle(Node<T> node, bool toLeft) {
        Node_2<T> middleChild = (Node_2<T>)MiddleChild!;
		Node_2<T> newNode;
        if (toLeft) {
            Node_3<T> newLeft = Node_3<T>.Of(node, middleChild.LeftChild!, middleChild.RightChild!);
            newNode = Node_2<T>.Of(newLeft, RightChild!);
            Link(middleChild.LeftNeighbour, newLeft);
            Link(LeftNeighbour, newNode);
            Link(newNode, RightNeighbour);
            return new ChildReplaceDeleteResult<T>(newNode.Minimum(), newNode);
        }
        Node_3<T> newNodeRight = Node_3<T>.Of(middleChild.LeftChild!, middleChild.RightChild!, node);
        newNode = Node_2<T>.Of(LeftChild!, newNodeRight);
        Link(newNodeRight, middleChild.RightNeighbour);
        Link(LeftNeighbour, newNode);
        Link(newNode, RightNeighbour);
        return new ChildReplaceDeleteResult<T>(newNode.Minimum(), newNode);
    }

    public DeleteResult<T> MergeToMiddle(Node<T> node, bool fromLeft) {
		Node_2<T> newNode;
        if (fromLeft) {
            Node_2<T> leftChild = (Node_2<T>)LeftChild!;
            Node_3<T> newLeft = Node_3<T>.Of(leftChild.LeftChild!, leftChild.RightChild!, node);
            newNode = Node_2<T>.Of(newLeft, RightChild!);
            Link(leftChild.LeftNeighbour, newLeft);
            Link(LeftNeighbour, newNode);
            Link(newNode, RightNeighbour);
            return new ChildReplaceDeleteResult<T>(newNode.Minimum(), newNode);
        }
        Node_2<T> rightChild = (Node_2<T>)RightChild!;
        Node_3<T> newRight = Node_3<T>.Of(node, rightChild.LeftChild!, rightChild.RightChild!);
        newNode = Node_2<T>.Of(LeftChild!, newRight);
        Link(newRight, rightChild.RightNeighbour);
        Link(LeftNeighbour, newNode);
        Link(newNode, RightNeighbour);
        return new ChildReplaceDeleteResult<T>(newNode.Minimum(), newNode);
    }
	
	public override string _DeepPrint_() {
		string node = $"[{MiddleValue}|{RightValue}]";
		if (IsLeaf) return node;
		string[] left = LeftChild!._DeepPrint_().Split(new[] {"\r\n", "\r", "\n"}, StringSplitOptions.None);
		string[] middle = MiddleChild!._DeepPrint_().Split(new[] {"\r\n", "\r", "\n"}, StringSplitOptions.None);
		string[] right = RightChild!._DeepPrint_().Split(new[] {"\r\n", "\r", "\n"}, StringSplitOptions.None);
		string leftNode = $"[{MiddleValue}";
		string rightNode = $"{RightValue}]";
		string print = $"{new string(' ', left[0].Length)}{leftNode}{new string(' ', middle[0].Length)}{rightNode}{new string(' ', right[0].Length)}\n";
		for (int i = 0; i < left.Length; i++) {
			print += $"{left[i]}{new string(' ', leftNode.Length)}{middle[i]}{new string(' ', rightNode.Length)}{right[i]}\n";
		}
		return print;		
	}

    public override string _ShallowPrint_() {
        return $"[{MiddleValue}|{RightValue}]";
    }
}

public class BPlusTree<T> where T : IComparable<T> {
	public Node<T>? Root {get; set;}
	public BPlusTree() {
		Root = null;
	}
	
	public bool Insert(T value) {
		if (Root == null) {
			Root = new Node_2<T>(value);
			return true;
		}
		InsertResult<T> result = Root.Insert(value);
		switch (result) {
			case NoChangeInsertResult<T> noChange:
				break;
			case ChildReplaceInsertResult<T> childReplace:
				Root = childReplace.Child;
				break;
			case ExpandInsertResult<T> expand:
				Root = Node_2<T>.Of(expand.LeftNode, expand.RightNode);
				break;
			default:
				throw new InvalidOperationException("Unknown Insert type.");
		}
		return true;
	}
	
	public bool Delete(T value) {
		if (Root == null) return false;
		DeleteResult<T> result = Root.Delete(value);
		switch (result) {
            case NoChangeDeleteResult<T> noChange:
				break;
            case ChildReplaceDeleteResult<T> childReplace:
				Root = childReplace.Child;
                if (Root != null) Root.Parent = null;
				break;
            case RebalanceDeleteResult<T> rebalance: 
				Root = rebalance.Child;
                if (Root != null) Root.Parent = null;
				break;
            default:
                throw new InvalidOperationException("Unknown DeleteResult type."); 
        }
		return true;
	}
	
	public string _DeepPrint_() {
		if (Root == null) return "";
		return Root._DeepPrint_();
	}

    public Node<T>? FingerSearch(Node<T> x, T y) {
        var node = x;
        int minComp = Comparer<T>.Default.Compare(node.MinimumValue, y);
        int maxComp = Comparer<T>.Default.Compare(y, node.MaximumValue);
        if ((minComp > 0) && (maxComp > 0)) return node.Search(y);
        else if (minComp < 0) node = node.LeftNeighbour;
        else node = node.RightNeighbour;

        return (node == null) ? null : FingerSearch(node.parent, y);
    }
}