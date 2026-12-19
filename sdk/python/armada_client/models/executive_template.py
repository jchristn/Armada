from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.standing_order_definition import StandingOrderDefinition


T = TypeVar("T", bound="ExecutiveTemplate")

_WIRE_NAMES = camel_names(
    "Id",
    "Title",
    "Description",
    "PromptTemplateName",
    "StandingOrder",
)


@_attrs_define
class ExecutiveTemplate:
    """
    Attributes:
        id (str):
        title (str):
        description (str):
        prompt_template_name (str):
        standing_order (StandingOrderDefinition):
    """

    id: str
    title: str
    description: str
    prompt_template_name: str
    standing_order: StandingOrderDefinition
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        title = self.title

        description = self.description

        prompt_template_name = self.prompt_template_name

        standing_order = self.standing_order.to_dict()

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Title": title,
                "Description": description,
                "PromptTemplateName": prompt_template_name,
                "StandingOrder": standing_order,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.standing_order_definition import StandingOrderDefinition  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        title = d.pop("Title")

        description = d.pop("Description")

        prompt_template_name = d.pop("PromptTemplateName")

        standing_order = StandingOrderDefinition.from_dict(d.pop("StandingOrder"))

        executive_template = cls(
            id=id,
            title=title,
            description=description,
            prompt_template_name=prompt_template_name,
            standing_order=standing_order,
        )

        executive_template.additional_properties = d
        return executive_template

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
