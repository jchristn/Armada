from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.gate_measure_status_enum import GateMeasureStatusEnum
from ..wire import camel_names

T = TypeVar("T", bound="GateMeasure")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Value",
    "Threshold",
    "Status",
    "Detail",
)


@_attrs_define
class GateMeasure:
    """
    Attributes:
        id (str):
        name (str):
        value (str):
        threshold (str):
        status (GateMeasureStatusEnum):
        detail (str):
    """

    id: str
    name: str
    value: str
    threshold: str
    status: GateMeasureStatusEnum
    detail: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        value = self.value

        threshold = self.threshold

        status = self.status.value

        detail = self.detail

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Name": name,
                "Value": value,
                "Threshold": threshold,
                "Status": status,
                "Detail": detail,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        value = d.pop("Value")

        threshold = d.pop("Threshold")

        status = GateMeasureStatusEnum(d.pop("Status"))

        detail = d.pop("Detail")

        gate_measure = cls(
            id=id,
            name=name,
            value=value,
            threshold=threshold,
            status=status,
            detail=detail,
        )

        gate_measure.additional_properties = d
        return gate_measure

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
