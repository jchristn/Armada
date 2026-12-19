from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RegistryPackageInput")

_WIRE_NAMES = camel_names(
    "RegistryId",
    "VesselId",
    "TenantId",
    "Package",
    "ArtifactPattern",
    "PublishCommand",
    "InstallCommand",
    "WithdrawCommand",
    "Platforms",
)


@_attrs_define
class RegistryPackageInput:
    """
    Attributes:
        registry_id (str | Unset):
        vessel_id (str | Unset):
        tenant_id (str | Unset):
        package (str | Unset):
        artifact_pattern (str | Unset):
        publish_command (None | str | Unset):
        install_command (None | str | Unset):
        withdraw_command (None | str | Unset):
        platforms (None | str | Unset):
    """

    registry_id: str | Unset = UNSET
    vessel_id: str | Unset = UNSET
    tenant_id: str | Unset = UNSET
    package: str | Unset = UNSET
    artifact_pattern: str | Unset = UNSET
    publish_command: None | str | Unset = UNSET
    install_command: None | str | Unset = UNSET
    withdraw_command: None | str | Unset = UNSET
    platforms: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        registry_id = self.registry_id

        vessel_id = self.vessel_id

        tenant_id = self.tenant_id

        package = self.package

        artifact_pattern = self.artifact_pattern

        publish_command: None | str | Unset
        if isinstance(self.publish_command, Unset):
            publish_command = UNSET
        else:
            publish_command = self.publish_command

        install_command: None | str | Unset
        if isinstance(self.install_command, Unset):
            install_command = UNSET
        else:
            install_command = self.install_command

        withdraw_command: None | str | Unset
        if isinstance(self.withdraw_command, Unset):
            withdraw_command = UNSET
        else:
            withdraw_command = self.withdraw_command

        platforms: None | str | Unset
        if isinstance(self.platforms, Unset):
            platforms = UNSET
        else:
            platforms = self.platforms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if registry_id is not UNSET:
            field_dict["RegistryId"] = registry_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if package is not UNSET:
            field_dict["Package"] = package
        if artifact_pattern is not UNSET:
            field_dict["ArtifactPattern"] = artifact_pattern
        if publish_command is not UNSET:
            field_dict["PublishCommand"] = publish_command
        if install_command is not UNSET:
            field_dict["InstallCommand"] = install_command
        if withdraw_command is not UNSET:
            field_dict["WithdrawCommand"] = withdraw_command
        if platforms is not UNSET:
            field_dict["Platforms"] = platforms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        registry_id = d.pop("RegistryId", UNSET)

        vessel_id = d.pop("VesselId", UNSET)

        tenant_id = d.pop("TenantId", UNSET)

        package = d.pop("Package", UNSET)

        artifact_pattern = d.pop("ArtifactPattern", UNSET)

        def _parse_publish_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        publish_command = _parse_publish_command(d.pop("PublishCommand", UNSET))

        def _parse_install_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        install_command = _parse_install_command(d.pop("InstallCommand", UNSET))

        def _parse_withdraw_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        withdraw_command = _parse_withdraw_command(d.pop("WithdrawCommand", UNSET))

        def _parse_platforms(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        platforms = _parse_platforms(d.pop("Platforms", UNSET))

        registry_package_input = cls(
            registry_id=registry_id,
            vessel_id=vessel_id,
            tenant_id=tenant_id,
            package=package,
            artifact_pattern=artifact_pattern,
            publish_command=publish_command,
            install_command=install_command,
            withdraw_command=withdraw_command,
            platforms=platforms,
        )

        registry_package_input.additional_properties = d
        return registry_package_input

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
