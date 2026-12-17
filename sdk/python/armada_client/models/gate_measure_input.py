from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.gate_measure_status_enum import GateMeasureStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="GateMeasureInput")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Value",
    "Threshold",
    "Status",
    "Detail",
)


@_attrs_define
class GateMeasureInput:
    """
    Attributes:
        id (str | Unset):
        name (str | Unset):
        value (str | Unset):
        threshold (str | Unset):
        status (GateMeasureStatusEnum | Unset):
        detail (str | Unset):
    """

    id: str | Unset = UNSET
    name: str | Unset = UNSET
    value: str | Unset = UNSET
    threshold: str | Unset = UNSET
    status: GateMeasureStatusEnum | Unset = UNSET
    detail: str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        value = self.value

        threshold = self.threshold

        status: str | Unset = UNSET
        if not isinstance(self.status, Unset):
            status = self.status.value

        detail = self.detail

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if name is not UNSET:
            field_dict["Name"] = name
        if value is not UNSET:
            field_dict["Value"] = value
        if threshold is not UNSET:
            field_dict["Threshold"] = threshold
        if status is not UNSET:
            field_dict["Status"] = status
        if detail is not UNSET:
            field_dict["Detail"] = detail

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

        name = d.pop("Name", UNSET)

        value = d.pop("Value", UNSET)

        threshold = d.pop("Threshold", UNSET)

        _status = d.pop("Status", UNSET)
        status: GateMeasureStatusEnum | Unset
        if isinstance(_status, Unset):
            status = UNSET
        else:
            status = GateMeasureStatusEnum(_status)

        detail = d.pop("Detail", UNSET)

        gate_measure_input = cls(
            id=id,
            name=name,
            value=value,
            threshold=threshold,
            status=status,
            detail=detail,
        )

        gate_measure_input.additional_properties = d
        return gate_measure_input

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
