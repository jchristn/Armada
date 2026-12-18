from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.executive_template import ExecutiveTemplate


T = TypeVar("T", bound="ExecutiveTemplateList")

_WIRE_NAMES = camel_names(
    "Templates",
)


@_attrs_define
class ExecutiveTemplateList:
    """
    Attributes:
        templates (list[ExecutiveTemplate]):
    """

    templates: list[ExecutiveTemplate]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        templates = []
        for templates_item_data in self.templates:
            templates_item = templates_item_data.to_dict()
            templates.append(templates_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Templates": templates,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.executive_template import ExecutiveTemplate  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        templates = []
        _templates = d.pop("Templates")
        for templates_item_data in _templates:
            templates_item = ExecutiveTemplate.from_dict(templates_item_data)

            templates.append(templates_item)

        executive_template_list = cls(
            templates=templates,
        )

        executive_template_list.additional_properties = d
        return executive_template_list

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
