from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.vessel_cleanup_item_status_enum import VesselCleanupItemStatusEnum
from ..models.vessel_cleanup_resource_type_enum import VesselCleanupResourceTypeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VesselCleanupItemResult")

_WIRE_NAMES = camel_names(
    "Key",
    "Status",
    "Message",
    "ResourceType",
    "Identity",
)


@_attrs_define
class VesselCleanupItemResult:
    """
    Attributes:
        key (str):
        status (VesselCleanupItemStatusEnum):
        message (str):
        resource_type (None | Unset | VesselCleanupResourceTypeEnum):
        identity (None | str | Unset):
    """

    key: str
    status: VesselCleanupItemStatusEnum
    message: str
    resource_type: None | Unset | VesselCleanupResourceTypeEnum = UNSET
    identity: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        key = self.key

        status = self.status.value

        message = self.message

        resource_type: None | str | Unset
        if isinstance(self.resource_type, Unset):
            resource_type = UNSET
        elif isinstance(self.resource_type, VesselCleanupResourceTypeEnum):
            resource_type = self.resource_type.value
        else:
            resource_type = self.resource_type

        identity: None | str | Unset
        if isinstance(self.identity, Unset):
            identity = UNSET
        else:
            identity = self.identity

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Key": key,
                "Status": status,
                "Message": message,
            }
        )
        if resource_type is not UNSET:
            field_dict["ResourceType"] = resource_type
        if identity is not UNSET:
            field_dict["Identity"] = identity

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        key = d.pop("Key")

        status = VesselCleanupItemStatusEnum(d.pop("Status"))

        message = d.pop("Message")

        def _parse_resource_type(data: object) -> None | Unset | VesselCleanupResourceTypeEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                resource_type_type_0 = VesselCleanupResourceTypeEnum(data)

                return resource_type_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VesselCleanupResourceTypeEnum, data)

        resource_type = _parse_resource_type(d.pop("ResourceType", UNSET))

        def _parse_identity(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        identity = _parse_identity(d.pop("Identity", UNSET))

        vessel_cleanup_item_result = cls(
            key=key,
            status=status,
            message=message,
            resource_type=resource_type,
            identity=identity,
        )

        vessel_cleanup_item_result.additional_properties = d
        return vessel_cleanup_item_result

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
