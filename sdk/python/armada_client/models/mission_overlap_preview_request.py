from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.mission_mode_enum import MissionModeEnum
from ..models.workspace_kind_enum import WorkspaceKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="MissionOverlapPreviewRequest")

_WIRE_NAMES = camel_names(
    "Title",
    "Description",
    "DependsOnMissionId",
    "ExcludeMissionId",
    "Mode",
    "OwnedPaths",
    "Employee",
    "Duty",
    "Pipeline",
    "Standalone",
    "WorkspaceKind",
)


@_attrs_define
class MissionOverlapPreviewRequest:
    """
    Attributes:
        title (None | str | Unset):
        description (None | str | Unset):
        depends_on_mission_id (None | str | Unset):
        exclude_mission_id (None | str | Unset):
        mode (MissionModeEnum | Unset):
        owned_paths (list[str] | None | Unset):
        employee (None | str | Unset):
        duty (DutyEnum | None | Unset):
        pipeline (None | str | Unset):
        standalone (bool | Unset):
        workspace_kind (WorkspaceKindEnum | Unset):
    """

    title: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    depends_on_mission_id: None | str | Unset = UNSET
    exclude_mission_id: None | str | Unset = UNSET
    mode: MissionModeEnum | Unset = UNSET
    owned_paths: list[str] | None | Unset = UNSET
    employee: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    pipeline: None | str | Unset = UNSET
    standalone: bool | Unset = UNSET
    workspace_kind: WorkspaceKindEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        depends_on_mission_id: None | str | Unset
        if isinstance(self.depends_on_mission_id, Unset):
            depends_on_mission_id = UNSET
        else:
            depends_on_mission_id = self.depends_on_mission_id

        exclude_mission_id: None | str | Unset
        if isinstance(self.exclude_mission_id, Unset):
            exclude_mission_id = UNSET
        else:
            exclude_mission_id = self.exclude_mission_id

        mode: str | Unset = UNSET
        if not isinstance(self.mode, Unset):
            mode = self.mode.value

        owned_paths: list[str] | None | Unset
        if isinstance(self.owned_paths, Unset):
            owned_paths = UNSET
        elif isinstance(self.owned_paths, list):
            owned_paths = self.owned_paths

        else:
            owned_paths = self.owned_paths

        employee: None | str | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        else:
            employee = self.employee

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        pipeline: None | str | Unset
        if isinstance(self.pipeline, Unset):
            pipeline = UNSET
        else:
            pipeline = self.pipeline

        standalone = self.standalone

        workspace_kind: str | Unset = UNSET
        if not isinstance(self.workspace_kind, Unset):
            workspace_kind = self.workspace_kind.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if title is not UNSET:
            field_dict["Title"] = title
        if description is not UNSET:
            field_dict["Description"] = description
        if depends_on_mission_id is not UNSET:
            field_dict["DependsOnMissionId"] = depends_on_mission_id
        if exclude_mission_id is not UNSET:
            field_dict["ExcludeMissionId"] = exclude_mission_id
        if mode is not UNSET:
            field_dict["Mode"] = mode
        if owned_paths is not UNSET:
            field_dict["OwnedPaths"] = owned_paths
        if employee is not UNSET:
            field_dict["Employee"] = employee
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if pipeline is not UNSET:
            field_dict["Pipeline"] = pipeline
        if standalone is not UNSET:
            field_dict["Standalone"] = standalone
        if workspace_kind is not UNSET:
            field_dict["WorkspaceKind"] = workspace_kind

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_depends_on_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        depends_on_mission_id = _parse_depends_on_mission_id(d.pop("DependsOnMissionId", UNSET))

        def _parse_exclude_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        exclude_mission_id = _parse_exclude_mission_id(d.pop("ExcludeMissionId", UNSET))

        _mode = d.pop("Mode", UNSET)
        mode: MissionModeEnum | Unset
        if isinstance(_mode, Unset):
            mode = UNSET
        else:
            mode = MissionModeEnum(_mode)

        def _parse_owned_paths(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                owned_paths_type_0 = cast(list[str], data)

                return owned_paths_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        owned_paths = _parse_owned_paths(d.pop("OwnedPaths", UNSET))

        def _parse_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

        def _parse_pipeline(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline = _parse_pipeline(d.pop("Pipeline", UNSET))

        standalone = d.pop("Standalone", UNSET)

        _workspace_kind = d.pop("WorkspaceKind", UNSET)
        workspace_kind: WorkspaceKindEnum | Unset
        if isinstance(_workspace_kind, Unset):
            workspace_kind = UNSET
        else:
            workspace_kind = WorkspaceKindEnum(_workspace_kind)

        mission_overlap_preview_request = cls(
            title=title,
            description=description,
            depends_on_mission_id=depends_on_mission_id,
            exclude_mission_id=exclude_mission_id,
            mode=mode,
            owned_paths=owned_paths,
            employee=employee,
            duty=duty,
            pipeline=pipeline,
            standalone=standalone,
            workspace_kind=workspace_kind,
        )

        mission_overlap_preview_request.additional_properties = d
        return mission_overlap_preview_request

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
