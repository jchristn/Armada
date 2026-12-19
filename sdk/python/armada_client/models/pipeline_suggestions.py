from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.pipeline_suggestion import PipelineSuggestion


T = TypeVar("T", bound="PipelineSuggestions")

_WIRE_NAMES = camel_names(
    "WindowDays",
    "Suggestions",
)


@_attrs_define
class PipelineSuggestions:
    """
    Attributes:
        window_days (int):
        suggestions (list[PipelineSuggestion]):
    """

    window_days: int
    suggestions: list[PipelineSuggestion]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        window_days = self.window_days

        suggestions = []
        for suggestions_item_data in self.suggestions:
            suggestions_item = suggestions_item_data.to_dict()
            suggestions.append(suggestions_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "WindowDays": window_days,
                "Suggestions": suggestions,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.pipeline_suggestion import PipelineSuggestion  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        window_days = d.pop("WindowDays")

        suggestions = []
        _suggestions = d.pop("Suggestions")
        for suggestions_item_data in _suggestions:
            suggestions_item = PipelineSuggestion.from_dict(suggestions_item_data)

            suggestions.append(suggestions_item)

        pipeline_suggestions = cls(
            window_days=window_days,
            suggestions=suggestions,
        )

        pipeline_suggestions.additional_properties = d
        return pipeline_suggestions

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
