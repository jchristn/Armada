from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.battery_pack_file import BatteryPackFile
    from ..models.battery_pack_info import BatteryPackInfo


T = TypeVar("T", bound="BatteryPackDetail")

_WIRE_NAMES = camel_names(
    "Id",
    "ManifestJson",
    "Info",
    "Files",
)


@_attrs_define
class BatteryPackDetail:
    """
    Attributes:
        id (str):
        manifest_json (str):
        info (BatteryPackInfo):
        files (list[BatteryPackFile]):
    """

    id: str
    manifest_json: str
    info: BatteryPackInfo
    files: list[BatteryPackFile]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        manifest_json = self.manifest_json

        info = self.info.to_dict()

        files = []
        for files_item_data in self.files:
            files_item = files_item_data.to_dict()
            files.append(files_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "ManifestJson": manifest_json,
                "Info": info,
                "Files": files,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.battery_pack_file import BatteryPackFile  # noqa: PLC0415
        from ..models.battery_pack_info import BatteryPackInfo  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        manifest_json = d.pop("ManifestJson")

        info = BatteryPackInfo.from_dict(d.pop("Info"))

        files = []
        _files = d.pop("Files")
        for files_item_data in _files:
            files_item = BatteryPackFile.from_dict(files_item_data)

            files.append(files_item)

        battery_pack_detail = cls(
            id=id,
            manifest_json=manifest_json,
            info=info,
            files=files,
        )

        battery_pack_detail.additional_properties = d
        return battery_pack_detail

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
