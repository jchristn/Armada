from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.objective_reorder_item import ObjectiveReorderItem


T = TypeVar("T", bound="ObjectiveReorderResult")

_WIRE_NAMES = camel_names(
    "Updated",
    "Items",
)


@_attrs_define
class ObjectiveReorderResult:
    """
    Attributes:
        updated (int):
        items (list[ObjectiveReorderItem]):
    """

    updated: int
    items: list[ObjectiveReorderItem]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        updated = self.updated

        items = []
        for items_item_data in self.items:
            items_item = items_item_data.to_dict()
            items.append(items_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Updated": updated,
                "Items": items,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.objective_reorder_item import ObjectiveReorderItem  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        updated = d.pop("Updated")

        items = []
        _items = d.pop("Items")
        for items_item_data in _items:
            items_item = ObjectiveReorderItem.from_dict(items_item_data)

            items.append(items_item)

        objective_reorder_result = cls(
            updated=updated,
            items=items,
        )

        objective_reorder_result.additional_properties = d
        return objective_reorder_result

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
