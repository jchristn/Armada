from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.gate_measure_input import GateMeasureInput
    from ..models.gate_pipeline_result_input import GatePipelineResultInput
    from ..models.gate_workspace_result_input import GateWorkspaceResultInput


T = TypeVar("T", bound="GateReportInput")

_WIRE_NAMES = camel_names(
    "Id",
    "UploadedUtc",
    "StartedUtc",
    "FinishedUtc",
    "ArmadaVersion",
    "Packs",
    "Pipelines",
    "Workspaces",
    "Measures",
    "Passed",
)


@_attrs_define
class GateReportInput:
    """
    Attributes:
        id (None | str | Unset):
        uploaded_utc (datetime.datetime | None | Unset):
        started_utc (datetime.datetime | Unset):
        finished_utc (datetime.datetime | Unset):
        armada_version (None | str | Unset):
        packs (list[str] | Unset):
        pipelines (list[GatePipelineResultInput] | Unset):
        workspaces (list[GateWorkspaceResultInput] | Unset):
        measures (list[GateMeasureInput] | Unset):
        passed (bool | Unset):
    """

    id: None | str | Unset = UNSET
    uploaded_utc: datetime.datetime | None | Unset = UNSET
    started_utc: datetime.datetime | Unset = UNSET
    finished_utc: datetime.datetime | Unset = UNSET
    armada_version: None | str | Unset = UNSET
    packs: list[str] | Unset = UNSET
    pipelines: list[GatePipelineResultInput] | Unset = UNSET
    workspaces: list[GateWorkspaceResultInput] | Unset = UNSET
    measures: list[GateMeasureInput] | Unset = UNSET
    passed: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id: None | str | Unset
        if isinstance(self.id, Unset):
            id = UNSET
        else:
            id = self.id

        uploaded_utc: None | str | Unset
        if isinstance(self.uploaded_utc, Unset):
            uploaded_utc = UNSET
        elif isinstance(self.uploaded_utc, datetime.datetime):
            uploaded_utc = utc_text(self.uploaded_utc)
        else:
            uploaded_utc = self.uploaded_utc

        started_utc: str | Unset = UNSET
        if not isinstance(self.started_utc, Unset):
            started_utc = utc_text(self.started_utc)

        finished_utc: str | Unset = UNSET
        if not isinstance(self.finished_utc, Unset):
            finished_utc = utc_text(self.finished_utc)

        armada_version: None | str | Unset
        if isinstance(self.armada_version, Unset):
            armada_version = UNSET
        else:
            armada_version = self.armada_version

        packs: list[str] | Unset = UNSET
        if not isinstance(self.packs, Unset):
            packs = self.packs

        pipelines: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.pipelines, Unset):
            pipelines = []
            for pipelines_item_data in self.pipelines:
                pipelines_item = pipelines_item_data.to_dict()
                pipelines.append(pipelines_item)

        workspaces: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.workspaces, Unset):
            workspaces = []
            for workspaces_item_data in self.workspaces:
                workspaces_item = workspaces_item_data.to_dict()
                workspaces.append(workspaces_item)

        measures: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.measures, Unset):
            measures = []
            for measures_item_data in self.measures:
                measures_item = measures_item_data.to_dict()
                measures.append(measures_item)

        passed = self.passed

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if uploaded_utc is not UNSET:
            field_dict["UploadedUtc"] = uploaded_utc
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if finished_utc is not UNSET:
            field_dict["FinishedUtc"] = finished_utc
        if armada_version is not UNSET:
            field_dict["ArmadaVersion"] = armada_version
        if packs is not UNSET:
            field_dict["Packs"] = packs
        if pipelines is not UNSET:
            field_dict["Pipelines"] = pipelines
        if workspaces is not UNSET:
            field_dict["Workspaces"] = workspaces
        if measures is not UNSET:
            field_dict["Measures"] = measures
        if passed is not UNSET:
            field_dict["Passed"] = passed

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.gate_measure_input import GateMeasureInput  # noqa: PLC0415
        from ..models.gate_pipeline_result_input import GatePipelineResultInput  # noqa: PLC0415
        from ..models.gate_workspace_result_input import GateWorkspaceResultInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        id = _parse_id(d.pop("Id", UNSET))

        def _parse_uploaded_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                uploaded_utc_type_0 = datetime.datetime.fromisoformat(data)

                return uploaded_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        uploaded_utc = _parse_uploaded_utc(d.pop("UploadedUtc", UNSET))

        _started_utc = d.pop("StartedUtc", UNSET)
        started_utc: datetime.datetime | Unset
        if isinstance(_started_utc, Unset):
            started_utc = UNSET
        else:
            started_utc = datetime.datetime.fromisoformat(_started_utc)

        _finished_utc = d.pop("FinishedUtc", UNSET)
        finished_utc: datetime.datetime | Unset
        if isinstance(_finished_utc, Unset):
            finished_utc = UNSET
        else:
            finished_utc = datetime.datetime.fromisoformat(_finished_utc)

        def _parse_armada_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        armada_version = _parse_armada_version(d.pop("ArmadaVersion", UNSET))

        packs = cast(list[str], d.pop("Packs", UNSET))

        _pipelines = d.pop("Pipelines", UNSET)
        pipelines: list[GatePipelineResultInput] | Unset = UNSET
        if _pipelines is not UNSET:
            pipelines = []
            for pipelines_item_data in _pipelines:
                pipelines_item = GatePipelineResultInput.from_dict(pipelines_item_data)

                pipelines.append(pipelines_item)

        _workspaces = d.pop("Workspaces", UNSET)
        workspaces: list[GateWorkspaceResultInput] | Unset = UNSET
        if _workspaces is not UNSET:
            workspaces = []
            for workspaces_item_data in _workspaces:
                workspaces_item = GateWorkspaceResultInput.from_dict(workspaces_item_data)

                workspaces.append(workspaces_item)

        _measures = d.pop("Measures", UNSET)
        measures: list[GateMeasureInput] | Unset = UNSET
        if _measures is not UNSET:
            measures = []
            for measures_item_data in _measures:
                measures_item = GateMeasureInput.from_dict(measures_item_data)

                measures.append(measures_item)

        passed = d.pop("Passed", UNSET)

        gate_report_input = cls(
            id=id,
            uploaded_utc=uploaded_utc,
            started_utc=started_utc,
            finished_utc=finished_utc,
            armada_version=armada_version,
            packs=packs,
            pipelines=pipelines,
            workspaces=workspaces,
            measures=measures,
            passed=passed,
        )

        gate_report_input.additional_properties = d
        return gate_report_input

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
