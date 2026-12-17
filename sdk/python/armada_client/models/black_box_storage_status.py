from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_storage_target_enum import BlackBoxStorageTargetEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_storage_target_usage import BlackBoxStorageTargetUsage
    from ..models.black_box_store_health import BlackBoxStoreHealth


T = TypeVar("T", bound="BlackBoxStorageStatus")

_WIRE_NAMES = camel_names(
    "Target",
    "Health",
    "FallbackToDatabase",
    "Usage",
    "ActiveMigrationId",
)


@_attrs_define
class BlackBoxStorageStatus:
    """
    Attributes:
        target (BlackBoxStorageTargetEnum):
        health (BlackBoxStoreHealth):
        fallback_to_database (bool):
        usage (list[BlackBoxStorageTargetUsage]):
        active_migration_id (None | str | Unset):
    """

    target: BlackBoxStorageTargetEnum
    health: BlackBoxStoreHealth
    fallback_to_database: bool
    usage: list[BlackBoxStorageTargetUsage]
    active_migration_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        target = self.target.value

        health = self.health.to_dict()

        fallback_to_database = self.fallback_to_database

        usage = []
        for usage_item_data in self.usage:
            usage_item = usage_item_data.to_dict()
            usage.append(usage_item)

        active_migration_id: None | str | Unset
        if isinstance(self.active_migration_id, Unset):
            active_migration_id = UNSET
        else:
            active_migration_id = self.active_migration_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Target": target,
                "Health": health,
                "FallbackToDatabase": fallback_to_database,
                "Usage": usage,
            }
        )
        if active_migration_id is not UNSET:
            field_dict["ActiveMigrationId"] = active_migration_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_storage_target_usage import BlackBoxStorageTargetUsage  # noqa: PLC0415
        from ..models.black_box_store_health import BlackBoxStoreHealth  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        target = BlackBoxStorageTargetEnum(d.pop("Target"))

        health = BlackBoxStoreHealth.from_dict(d.pop("Health"))

        fallback_to_database = d.pop("FallbackToDatabase")

        usage = []
        _usage = d.pop("Usage")
        for usage_item_data in _usage:
            usage_item = BlackBoxStorageTargetUsage.from_dict(usage_item_data)

            usage.append(usage_item)

        def _parse_active_migration_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        active_migration_id = _parse_active_migration_id(d.pop("ActiveMigrationId", UNSET))

        black_box_storage_status = cls(
            target=target,
            health=health,
            fallback_to_database=fallback_to_database,
            usage=usage,
            active_migration_id=active_migration_id,
        )

        black_box_storage_status.additional_properties = d
        return black_box_storage_status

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
