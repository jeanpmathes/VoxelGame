// <copyright file="ContentControlBase.cs" company="VoxelGame">
//     VoxelGame - a voxel-based video game.
//     Copyright (C) 2026 Jean Patrick Mathes
//
//     This program is free software: you can redistribute it and/or modify
//     it under the terms of the GNU General Public License as published by
//     the Free Software Foundation, either version 3 of the License, or
//     (at your option) any later version.
//
//     This program is distributed in the hope that it will be useful,
//     but WITHOUT ANY WARRANTY; without even the implied warranty of
//     MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//     GNU General Public License for more details.
//
//     You should have received a copy of the GNU General Public License
//     along with this program.  If not, see <https://www.gnu.org/licenses/>.
// </copyright>
// <author>jeanpmathes</author>

using System;
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls.Templates;

namespace VoxelGame.GUI.Controls.Bases;

/// <summary>
///     Abstract base class for a content control, which is a control that displays content using a content template.
/// </summary>
/// <typeparam name="TContent">The type of the content.</typeparam>
/// <typeparam name="TControl">The concrete type of the control.</typeparam>
[GeneratePropertyAccessors]
public abstract partial class ContentControlBase<TContent, TControl> : Control<TControl>
    where TContent : class
    where TControl : ContentControlBase<TContent, TControl>
{
    /// <summary>
    ///     Creates a new instance of the <see cref="ContentControlBase{TContent, TControl}" /> class.
    /// </summary>
    protected ContentControlBase() {}

    /// <inheritdoc />
    protected override void OnInvalidateContext()
    {
        UpdateChild();
    }

    private void UpdateChild()
    {
        TContent content = Content.Value;

        if (content == null)
        {
            SetChild(null);
            return;
        }

        IContentTemplate template = GetContentTemplate(content);

        SetChild(template.TryApply(content, out Control? child)
            ? child
            : Templates.ContentTemplate.Default.Apply(content));
    }

    private IContentTemplate GetContentTemplate(Object content)
    {
        if (ContentTemplate.Value is {} localTemplate)
            return localTemplate;

        return Context.GetContentTemplate(content);
    }

    #region PROPERTIES

    /// <summary>
    ///     The content to display. While the content is <see langword="null" />, which is the default, the control has no
    ///     child and its default <see cref="Control.Visibility" /> is <see cref="Visibility.Collapsed" />. To remove the
    ///     content, set it to <c>null!</c>.
    /// </summary>
    protected static readonly Property<TContent, ContentControlBase<TContent, TControl>> ContentProperty =
        Property.Declare<TContent, ContentControlBase<TContent, TControl>>(
            nameof(Content),
            default(TContent)!,
            onChanged: static (self, _, _) => self.UpdateChild());

    /// <summary>
    ///     The template used to display the content.
    ///     If not set, the template will be retrieved from the context based on the content type.
    /// </summary>
    protected static readonly Property<ContentTemplate<TContent>?, ContentControlBase<TContent, TControl>> ContentTemplateProperty =
        Property.Declare<ContentTemplate<TContent>?, ContentControlBase<TContent, TControl>>(
            nameof(ContentTemplate),
            (ContentTemplate<TContent>?) null,
            onChanged: static (self, _, _) => self.UpdateChild());

    static ContentControlBase()
    {
        VisibilityProperty.Override<ContentControlBase<TContent, TControl>>(static (self, visibility) =>
            self.Content.Value is null ? GUI.Visibility.Collapsed : visibility);
    }

    #endregion PROPERTIES
}
