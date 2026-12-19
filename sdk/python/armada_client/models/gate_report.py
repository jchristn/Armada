from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.gate_measure import GateMeasure
    from ..models.gate_pipeline_result import GatePipelineResult
    from ..models.gate_workspace_result import GateWorkspaceResult


T = TypeVar("T", bound="GateReport")

_WIRE_NAMES = camel_names(
    "StartedUtc",
    "FinishedUtc",
    "Packs",
    "Pipelines",
    "Workspaces",
    "Measures",
    "Passed",
    "Id",
    "UploadedUtc",
    "ArmadaVersion",
)


@_attrs_define
class GateReport:
    """
    Attributes:
        started_utc (datetime.datetime):
        finished_utc (datetime.datetime):
        packs (list[str]):
        pipelines (list[GatePipelineResult]):
        workspaces (list[GateWorkspaceResult]):
        measures (list[GateMeasure]):
        passed (bool):
        id (None | str | Unset):
        uploaded_utc (datetime.datetime | None | Unset):
        armada_version (None | str | Unset):
    """

    started_utc: datetime.datetime
    finished_utc: datetime.datetime
    packs: list[str]
    pipelines: list[GatePipelineResult]
    workspaces: list[GateWorkspaceResult]
    measures: list[GateMeasure]
    passed: bool
    id: None | str | Unset = UNSET
    uploaded_utc: datetime.datetime | None | Unset = UNSET
    armada_version: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        started_utc = utc_text(self.started_utc)

        finished_utc = utc_text(self.finished_utc)

        packs = self.packs

        pipelines = []
        for pipelines_item_data in self.pipelines:
            pipelines_item = pipelines_item_data.to_dict()
            pipelines.append(pipelines_item)

        workspaces = []
        for workspaces_item_data in self.workspaces:
            workspaces_item = workspaces_item_data.to_dict()
            workspaces.append(workspaces_item)

        measures = []
        for measures_item_data in self.measures:
            measures_item = measures_item_data.to_dict()
            measures.append(measures_item)

        passed = self.passed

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

        armada_version: None | str | Unset
        if isinstance(self.armada_version, Unset):
            armada_version = UNSET
        else:
            armada_version = self.armada_version

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "StartedUtc": started_utc,
                "FinishedUtc": finished_utc,
                "Packs": packs,
                "Pipelines": pipelines,
                "Workspaces": workspaces,
                "Measures": measures,
                "Passed": passed,
            }
        )
        if id is not UNSET:
            field_dict["Id"] = id
        if uploaded_utc is not UNSET:
            field_dict["UploadedUtc"] = uploaded_utc
        if armada_version is not UNSET:
            field_dict["ArmadaVersion"] = armada_version

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.gate_measure import GateMeasure  # noqa: PLC0415
        from ..models.gate_pipeline_result import GatePipelineResult  # noqa: PLC0415
        from ..models.gate_workspace_result import GateWorkspaceResult  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        started_utc = datetime.datetime.fromisoformat(d.pop("StartedUtc"))

        finished_utc = datetime.datetime.fromisoformat(d.pop("FinishedUtc"))

        packs = cast(list[str], d.pop("Packs"))

        pipelines = []
        _pipelines = d.pop("Pipelines")
        for pipelines_item_data in _pipelines:
            pipelines_item = GatePipelineResult.from_dict(pipelines_item_data)

            pipelines.append(pipelines_item)

        workspaces = []
        _workspaces = d.pop("Workspaces")
        for workspaces_item_data in _workspaces:
            workspaces_item = GateWorkspaceResult.from_dict(workspaces_item_data)

            workspaces.append(workspaces_item)

        measures = []
        _measures = d.pop("Measures")
        for measures_item_data in _measures:
            measures_item = GateMeasure.from_dict(measures_item_data)

            measures.append(measures_item)

        passed = d.pop("Passed")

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

        def _parse_armada_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        armada_version = _parse_armada_version(d.pop("ArmadaVersion", UNSET))

        gate_report = cls(
            started_utc=started_utc,
            finished_utc=finished_utc,
            packs=packs,
            pipelines=pipelines,
            workspaces=workspaces,
            measures=measures,
            passed=passed,
            id=id,
            uploaded_utc=uploaded_utc,
            armada_version=armada_version,
        )

        gate_report.additional_properties = d
        return gate_report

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
