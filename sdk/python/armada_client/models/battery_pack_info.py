from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.battery_task_info import BatteryTaskInfo


T = TypeVar("T", bound="BatteryPackInfo")

_WIRE_NAMES = camel_names(
    "Id",
    "Version",
    "SchemaVersion",
    "Valid",
    "Errors",
    "Toolchain",
    "Tasks",
    "TaskCount",
    "ToolchainCount",
    "Name",
    "Domain",
    "Description",
    "ManifestHash",
)


@_attrs_define
class BatteryPackInfo:
    """
    Attributes:
        id (str):
        version (int):
        schema_version (int):
        valid (bool):
        errors (list[str]):
        toolchain (list[str]):
        tasks (list[BatteryTaskInfo]):
        task_count (int):
        toolchain_count (int):
        name (None | str | Unset):
        domain (None | str | Unset):
        description (None | str | Unset):
        manifest_hash (None | str | Unset):
    """

    id: str
    version: int
    schema_version: int
    valid: bool
    errors: list[str]
    toolchain: list[str]
    tasks: list[BatteryTaskInfo]
    task_count: int
    toolchain_count: int
    name: None | str | Unset = UNSET
    domain: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    manifest_hash: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        version = self.version

        schema_version = self.schema_version

        valid = self.valid

        errors = self.errors

        toolchain = self.toolchain

        tasks = []
        for tasks_item_data in self.tasks:
            tasks_item = tasks_item_data.to_dict()
            tasks.append(tasks_item)

        task_count = self.task_count

        toolchain_count = self.toolchain_count

        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        domain: None | str | Unset
        if isinstance(self.domain, Unset):
            domain = UNSET
        else:
            domain = self.domain

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        manifest_hash: None | str | Unset
        if isinstance(self.manifest_hash, Unset):
            manifest_hash = UNSET
        else:
            manifest_hash = self.manifest_hash

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Version": version,
                "SchemaVersion": schema_version,
                "Valid": valid,
                "Errors": errors,
                "Toolchain": toolchain,
                "Tasks": tasks,
                "TaskCount": task_count,
                "ToolchainCount": toolchain_count,
            }
        )
        if name is not UNSET:
            field_dict["Name"] = name
        if domain is not UNSET:
            field_dict["Domain"] = domain
        if description is not UNSET:
            field_dict["Description"] = description
        if manifest_hash is not UNSET:
            field_dict["ManifestHash"] = manifest_hash

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.battery_task_info import BatteryTaskInfo  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        version = d.pop("Version")

        schema_version = d.pop("SchemaVersion")

        valid = d.pop("Valid")

        errors = cast(list[str], d.pop("Errors"))

        toolchain = cast(list[str], d.pop("Toolchain"))

        tasks = []
        _tasks = d.pop("Tasks")
        for tasks_item_data in _tasks:
            tasks_item = BatteryTaskInfo.from_dict(tasks_item_data)

            tasks.append(tasks_item)

        task_count = d.pop("TaskCount")

        toolchain_count = d.pop("ToolchainCount")

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_domain(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        domain = _parse_domain(d.pop("Domain", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_manifest_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        manifest_hash = _parse_manifest_hash(d.pop("ManifestHash", UNSET))

        battery_pack_info = cls(
            id=id,
            version=version,
            schema_version=schema_version,
            valid=valid,
            errors=errors,
            toolchain=toolchain,
            tasks=tasks,
            task_count=task_count,
            toolchain_count=toolchain_count,
            name=name,
            domain=domain,
            description=description,
            manifest_hash=manifest_hash,
        )

        battery_pack_info.additional_properties = d
        return battery_pack_info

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
