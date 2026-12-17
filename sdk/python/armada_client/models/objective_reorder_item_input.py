from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ObjectiveReorderItemInput")

_WIRE_NAMES = camel_names(
    "ObjectiveId",
    "Rank",
)


@_attrs_define
class ObjectiveReorderItemInput:
    """
    Attributes:
        objective_id (str | Unset):
        rank (int | Unset):
    """

    objective_id: str | Unset = UNSET
    rank: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        objective_id = self.objective_id

        rank = self.rank

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if rank is not UNSET:
            field_dict["Rank"] = rank

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        objective_id = d.pop("ObjectiveId", UNSET)

        rank = d.pop("Rank", UNSET)

        objective_reorder_item_input = cls(
            objective_id=objective_id,
            rank=rank,
        )

        objective_reorder_item_input.additional_properties = d
        return objective_reorder_item_input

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
