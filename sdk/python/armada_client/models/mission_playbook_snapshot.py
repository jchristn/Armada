from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.playbook_delivery_mode_enum import PlaybookDeliveryModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="MissionPlaybookSnapshot")

_WIRE_NAMES = camel_names(
    "FileName",
    "Content",
    "DeliveryMode",
    "PlaybookId",
    "Description",
    "ResolvedPath",
    "WorktreeRelativePath",
    "SourceLastUpdateUtc",
)


@_attrs_define
class MissionPlaybookSnapshot:
    """
    Attributes:
        file_name (str):
        content (str):
        delivery_mode (PlaybookDeliveryModeEnum):
        playbook_id (None | str | Unset):
        description (None | str | Unset):
        resolved_path (None | str | Unset):
        worktree_relative_path (None | str | Unset):
        source_last_update_utc (datetime.datetime | None | Unset):
    """

    file_name: str
    content: str
    delivery_mode: PlaybookDeliveryModeEnum
    playbook_id: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    resolved_path: None | str | Unset = UNSET
    worktree_relative_path: None | str | Unset = UNSET
    source_last_update_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        file_name = self.file_name

        content = self.content

        delivery_mode = self.delivery_mode.value

        playbook_id: None | str | Unset
        if isinstance(self.playbook_id, Unset):
            playbook_id = UNSET
        else:
            playbook_id = self.playbook_id

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        resolved_path: None | str | Unset
        if isinstance(self.resolved_path, Unset):
            resolved_path = UNSET
        else:
            resolved_path = self.resolved_path

        worktree_relative_path: None | str | Unset
        if isinstance(self.worktree_relative_path, Unset):
            worktree_relative_path = UNSET
        else:
            worktree_relative_path = self.worktree_relative_path

        source_last_update_utc: None | str | Unset
        if isinstance(self.source_last_update_utc, Unset):
            source_last_update_utc = UNSET
        elif isinstance(self.source_last_update_utc, datetime.datetime):
            source_last_update_utc = utc_text(self.source_last_update_utc)
        else:
            source_last_update_utc = self.source_last_update_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "FileName": file_name,
                "Content": content,
                "DeliveryMode": delivery_mode,
            }
        )
        if playbook_id is not UNSET:
            field_dict["PlaybookId"] = playbook_id
        if description is not UNSET:
            field_dict["Description"] = description
        if resolved_path is not UNSET:
            field_dict["ResolvedPath"] = resolved_path
        if worktree_relative_path is not UNSET:
            field_dict["WorktreeRelativePath"] = worktree_relative_path
        if source_last_update_utc is not UNSET:
            field_dict["SourceLastUpdateUtc"] = source_last_update_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        file_name = d.pop("FileName")

        content = d.pop("Content")

        delivery_mode = PlaybookDeliveryModeEnum(d.pop("DeliveryMode"))

        def _parse_playbook_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        playbook_id = _parse_playbook_id(d.pop("PlaybookId", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_resolved_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        resolved_path = _parse_resolved_path(d.pop("ResolvedPath", UNSET))

        def _parse_worktree_relative_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        worktree_relative_path = _parse_worktree_relative_path(d.pop("WorktreeRelativePath", UNSET))

        def _parse_source_last_update_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                source_last_update_utc_type_0 = datetime.datetime.fromisoformat(data)

                return source_last_update_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        source_last_update_utc = _parse_source_last_update_utc(d.pop("SourceLastUpdateUtc", UNSET))

        mission_playbook_snapshot = cls(
            file_name=file_name,
            content=content,
            delivery_mode=delivery_mode,
            playbook_id=playbook_id,
            description=description,
            resolved_path=resolved_path,
            worktree_relative_path=worktree_relative_path,
            source_last_update_utc=source_last_update_utc,
        )

        mission_playbook_snapshot.additional_properties = d
        return mission_playbook_snapshot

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
